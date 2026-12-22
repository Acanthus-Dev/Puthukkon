using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK102: IHttpActionResult / HttpResponseMessage returns → IActionResult / ActionResult&lt;T&gt;.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK102_WebApiResultsAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK102)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Web.Http.ApiController") is not { } controller)
            return;

        var results = new[] { capabilities.GetType("System.Web.Http.IHttpActionResult"), capabilities.GetType("System.Net.Http.HttpResponseMessage") };
        context.RegisterSymbolAction(
            c =>
            {
                var type = (INamedTypeSymbol)c.Symbol;
                if (!type.IsOrInherits(controller))
                    return;

                var count = type.GetMembers().OfType<IMethodSymbol>().Count(m => m is { MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Public }
                    && results.Any(r => (m.ReturnType.IsTaskLike() && m.ReturnType is INamedTypeSymbol { TypeArguments: { Length: 1 } t } ? t[0] : m.ReturnType).Is(r)));
                if (count > 0)
                    c.ReportDiagnostic(Finding(type.Locations[0], null, [count, type.Name]));
            },
            SymbolKind.NamedType);
    }
}
