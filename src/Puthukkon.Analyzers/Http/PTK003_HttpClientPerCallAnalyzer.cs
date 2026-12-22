using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Http;

/// <summary>PTK003: <c>new HttpClient()</c> per call → <c>IHttpClientFactory</c> or a shared client.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK003_HttpClientPerCallAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK003)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Net.Http.HttpClient") is not { } httpClient)
            return;

        var hasPooledLifetime = capabilities.HasMember("System.Net.Http.SocketsHttpHandler", "PooledConnectionLifetime");
        var entryPoint = context.Compilation.GetEntryPoint(context.CancellationToken);
        context.RegisterOperationAction(
            c =>
            {
                var creation = (IObjectCreationOperation)c.Operation;
                if (!creation.Type.Is(httpClient) || !IsPerCall(creation, c.ContainingSymbol, entryPoint))
                    return;

                var advice = PuthukkonOptions.For(c.Options, creation.Syntax.SyntaxTree).PreferHttpClientFactory
                    ? "inject it through IHttpClientFactory (services.AddHttpClient)"
                    : hasPooledLifetime
                        ? "share one static instance with SocketsHttpHandler.PooledConnectionLifetime"
                        : "share one static instance";
                c.ReportDiagnostic(Finding(creation.Syntax.GetLocation(), null, [advice]));
            },
            OperationKind.ObjectCreation);
    }

    private static bool IsPerCall(IObjectCreationOperation creation, ISymbol containing, IMethodSymbol? entryPoint)
    {
        if (containing is not IMethodSymbol method || method.Is(entryPoint) || method.MethodKind == MethodKind.StaticConstructor)
            return false;

        // The caller owns the handler: this client is only a thin wrapper.
        if (creation.Arguments.Any(a => a.Parameter?.Name == "disposeHandler" && a.Value.ConstantValue is { HasValue: true, Value: false }))
            return false;

        // A handler that comes in from outside decides how connections are pooled (typical for tests).
        if (creation.Arguments.Any(a => a.Parameter?.Name == "handler" && Unwrap(a.Value) is IParameterReferenceOperation or IFieldReferenceOperation))
            return false;

        for (var parent = creation.Parent; parent is not null; parent = parent.Parent)
        {
            switch (parent)
            {
                case IConversionOperation or ICoalesceOperation or IParenthesizedOperation or IObjectOrCollectionInitializerOperation:
                    continue;
                case ISimpleAssignmentOperation { Target: IFieldReferenceOperation or IPropertyReferenceOperation }:
                case ICoalesceAssignmentOperation { Target: IFieldReferenceOperation or IPropertyReferenceOperation }:
                case IReturnOperation:
                    return false;
                case IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declarator }:
                    return !Escapes(declarator.Symbol, creation);
                default:
                    return parent.Syntax.FirstAncestorOrSelf<BaseFieldDeclarationSyntax>() is null;
            }
        }

        return true;
    }

    private static IOperation Unwrap(IOperation value) => value is IConversionOperation conversion ? conversion.Operand : value;

    // var client = new HttpClient(); ... return client;  or  _client = client;
    private static bool Escapes(ILocalSymbol local, IOperation creation)
    {
        var root = creation;
        while (root.Parent is not null)
            root = root.Parent;

        return root.Descendants().OfType<ILocalReferenceOperation>().Where(r => local.Is(r.Local)).Any(r =>
        {
            var parent = r.Parent is IConversionOperation conversion ? conversion.Parent : r.Parent;
            return parent is IReturnOperation
                or ISimpleAssignmentOperation { Target: IFieldReferenceOperation or IPropertyReferenceOperation }
                or IObjectOrCollectionInitializerOperation;
        });
    }
}
