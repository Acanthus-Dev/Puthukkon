using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Http;

/// <summary>PTK004: <c>WebClient</c> / <c>WebRequest</c> → <c>HttpClient</c>, only where the SDK does not warn yet.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK004_WebClientAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK004)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var webClient = capabilities.GetType("System.Net.WebClient");
        var webRequest = capabilities.GetType("System.Net.WebRequest");

        if (webClient is not null && !IsObsolete(webClient) && !webClient.InstanceConstructors.Any(IsObsolete))
        {
            context.RegisterOperationAction(
                c =>
                {
                    if (((IObjectCreationOperation)c.Operation).Type.Is(webClient))
                        c.ReportDiagnostic(Finding(c.Operation.Syntax.GetLocation(), null, ["WebClient"]));
                },
                OperationKind.ObjectCreation);
        }

        if (webRequest is not null && !webRequest.GetMembers("Create").Any(IsObsolete))
        {
            context.RegisterOperationAction(
                c =>
                {
                    var method = ((IInvocationOperation)c.Operation).TargetMethod;
                    if (method.Name is "Create" or "CreateHttp" or "CreateDefault" && method.ContainingType.Is(webRequest))
                        c.ReportDiagnostic(Finding(c.Operation.Syntax.GetLocation(), null, ["HttpWebRequest"]));
                },
                OperationKind.Invocation);
        }
    }

    private static bool IsObsolete(ISymbol symbol) => symbol.HasAttribute("System", "ObsoleteAttribute");
}
