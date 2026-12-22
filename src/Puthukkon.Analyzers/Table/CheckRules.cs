using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Analyzers.Http;

namespace Puthukkon.Analyzers.Table;

/// <summary>
/// Tier 2 rules: one starting point and a chain of shared checks, cheap checks first. Each rule here has
/// <c>"implementation": "checks"</c> in <c>rules.json</c>. See <c>docs/11-rule-table.md</c>.
/// </summary>
public static class CheckRules
{
    /// <summary>All Tier 2 rules, ordered by ID.</summary>
    public static readonly ImmutableArray<TableRule> All = ImmutableArray.Create<TableRule>(
        // PTK003: new HttpClient() per call → IHttpClientFactory or a shared client.
        Rule.On<IObjectCreationOperation>(Descriptors.PTK003, OperationKind.ObjectCreation)
            .Requires(HttpApi.HttpClient)
            .Where(Creation.OfRequiredType)
            .Where(HttpApi.OwnsItsConnections)
            .Where(When.CreatedPerCall)
            .Report(HttpApi.SharedClientAdvice),

        // PTK009: changing HttpClient.DefaultRequestHeaders per request → headers on HttpRequestMessage.
        Rule.On<IPropertyReferenceOperation>(Descriptors.PTK009, OperationKind.PropertyReference)
            .Requires(HttpApi.HttpClient)
            .Where(Property.Named("DefaultRequestHeaders"))
            .Where(When.Mutated(HttpApi.HeaderMutators))
            .Where(When.InOrdinaryMethod)
            .Where(SameInstance.AlsoCalls(HttpApi.Sends)),

        // PTK015: ContinueWith chains → await. A chain is reported once, on its last ContinueWith.
        Rule.On<IInvocationOperation>(Descriptors.PTK015, OperationKind.Invocation)
            .Requires("System.Threading.Tasks.Task")
            .Where(Call.ToOrDerived("ContinueWith"))
            .Where(When.NotInside(Call.ToOrDerived("ContinueWith")))
            .Where(Call.WrittenOnAnInstance)
            .At(Locations.MethodName)
            .Report(_ => []),

        // PTK035: Properties.Settings.Default → options / user settings service.
        Rule.On<IPropertyReferenceOperation>(Descriptors.PTK035, OperationKind.PropertyReference)
            .Requires("System.Configuration.ApplicationSettingsBase")
            .Where(Property.NamedOnDerived("Default"))
            .Where(Property.IsStatic)
            .Report(settings => [settings.Parent is IPropertyReferenceOperation value
                ? $"{settings.Property.ContainingType.Name}.{value.Property.Name}"
                : settings.Property.ContainingType.Name]),

        // PTK064: DataSet / DataTable as return type → typed models.
        Rule.OnSymbol<IMethodSymbol>(Descriptors.PTK064, SymbolKind.Method)
            .Where(Method.Ordinary)
            .Where(Method.PublicApi)
            .Where(Method.Returns("System.Data.DataSet", "System.Data.DataTable"))
            .Report(method => [method.Name, Method.ResultType(method).Name]),

        // PTK070: Console / Debug / Trace output → ILogger.
        Rule.On<IInvocationOperation>(Descriptors.PTK070, OperationKind.Invocation)
            .Requires("Microsoft.Extensions.Logging.ILogger")
            .Where(Call.ToAnyOf(
                ["System.Console", "System.Diagnostics.Debug", "System.Diagnostics.Trace"],
                "Write", "WriteLine", "WriteIf", "WriteLineIf", "Print", "TraceError", "TraceWarning", "TraceInformation"))
            .Where(When.NotInEntryPoint)
            .Where(When.NotInTopLevelStatements)
            .Report(call => [$"{call.TargetMethod.ContainingType.Name}.{call.TargetMethod.Name}"]),

        // PTK112: OWIN Startup.Configuration(IAppBuilder) → ASP.NET Core middleware.
        Rule.OnSymbol<IMethodSymbol>(Descriptors.PTK112, SymbolKind.Method)
            .Requires("Owin.IAppBuilder")
            .Where(Method.Ordinary)
            .Where(Method.TakesRequiredType)
            .Report(method => [$"{method.ContainingType.Name}.{method.Name}"]),

        // PTK142: IMemoryCache and a distributed cache in one class → HybridCache.
        Rule.OnSymbol<INamedTypeSymbol>(Descriptors.PTK142, SymbolKind.NamedType)
            .Requires("Microsoft.Extensions.Caching.Memory.IMemoryCache")
            .Where(Class.HasFieldOfRequiredType)
            .Where(Class.HasFieldOfAnyType(
                "Microsoft.Extensions.Caching.Distributed.IDistributedCache", "StackExchange.Redis.IDatabase", "StackExchange.Redis.IConnectionMultiplexer"))
            .Report((type, context) =>
            [
                type.Name,
                context.Capabilities.HasType("Microsoft.Extensions.Caching.Hybrid.HybridCache") ? Suffix.None : Suffix.AddPackage("Microsoft.Extensions.Caching.Hybrid"),
            ]),

        // PTK143: ConnectionMultiplexer.Connect per call → one shared multiplexer.
        Rule.On<IInvocationOperation>(Descriptors.PTK143, OperationKind.Invocation)
            .Requires("StackExchange.Redis.ConnectionMultiplexer")
            .Where(Call.To("Connect", "ConnectAsync"))
            .Where(When.CreatedPerCall)
            .Where(When.NoParameterOfType("Microsoft.Extensions.DependencyInjection.IServiceCollection"))
            .Report((_, context) => [context.ContainingSymbol.Name]),

        // PTK155: SaveChanges in a loop → one SaveChanges after the loop.
        Rule.On<IInvocationOperation>(Descriptors.PTK155, OperationKind.Invocation)
            .RequiresEntityFramework()
            .Where(Call.Named("SaveChanges", "SaveChangesAsync"))
            .Where(Ef.CalledOnContext)
            .Where(When.InLoopUnconditionally)
            .Report(call => [call.TargetMethod.Name]),

        // PTK158: new DbContext() in application code → injected context or IDbContextFactory.
        Rule.On<IObjectCreationOperation>(Descriptors.PTK158, OperationKind.ObjectCreation)
            .OnlyIf(capabilities => capabilities.HasType("Microsoft.Extensions.DependencyInjection.IServiceCollection"))
            .RequiresEntityFramework()
            .Where(Ef.CreatesContext)
            .Where(When.NotInLambda)
            .Where(When.NotInEntryPoint)
            .Where(When.NotInTypeEndingWith("Factory", "Tests", "Fixture"))
            .At(Locations.CreationSpan)
            .Report(creation => [creation.Type!.Name]),

        // PTK241: Rfc2898DeriveBytes with SHA-1 → explicit SHA-256.
        Rule.On<IObjectCreationOperation>(Descriptors.PTK241, OperationKind.ObjectCreation)
            .Requires("System.Security.Cryptography.Rfc2898DeriveBytes")
            .Where(Creation.OfRequiredType)
            .Where(Creation.ConstructorNotObsolete)
            .Where((creation, _) => !creation.Constructor!.Parameters.Any(p => p.Type.Name == "HashAlgorithmName"))
            .At(Locations.CreationSpan)
            .Report(creation => [creation.Constructor!.Parameters.Any(p => p.Name == "iterations") ? "" : " with only 1000 iterations"]));
}
