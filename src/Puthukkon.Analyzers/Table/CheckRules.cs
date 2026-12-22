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

        // PTK143: ConnectionMultiplexer.Connect per call → one shared multiplexer.
        Rule.On<IInvocationOperation>(Descriptors.PTK143, OperationKind.Invocation)
            .Requires("StackExchange.Redis.ConnectionMultiplexer")
            .Where(Call.To("Connect", "ConnectAsync"))
            .Where(When.CreatedPerCall)
            .Where(When.NoParameterOfType("Microsoft.Extensions.DependencyInjection.IServiceCollection"))
            .Report((_, context) => [context.ContainingSymbol.Name]),

        // PTK241: Rfc2898DeriveBytes with SHA-1 → explicit SHA-256.
        Rule.On<IObjectCreationOperation>(Descriptors.PTK241, OperationKind.ObjectCreation)
            .Requires("System.Security.Cryptography.Rfc2898DeriveBytes")
            .Where(Creation.OfRequiredType)
            .Where(Creation.ConstructorNotObsolete)
            .Where((creation, _) => !creation.Constructor!.Parameters.Any(p => p.Type.Name == "HashAlgorithmName"))
            .At(Locations.CreationSpan)
            .Report(creation => [creation.Constructor!.Parameters.Any(p => p.Name == "iterations") ? "" : " with only 1000 iterations"]));
}
