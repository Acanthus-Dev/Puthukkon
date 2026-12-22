using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK112: OWIN Startup → ASP.NET Core middleware.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK112_OwinStartupAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK112)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("Owin.IAppBuilder") is not { } builder)
            return;

        context.RegisterSymbolAction(
            c =>
            {
                var method = (IMethodSymbol)c.Symbol;
                if (method.MethodKind == MethodKind.Ordinary && method.Parameters.Any(p => p.Type.Is(builder)))
                    c.ReportDiagnostic(Finding(method.Locations[0], null, [$"{method.ContainingType.Name}.{method.Name}"]));
            },
            SymbolKind.Method);
    }
}
