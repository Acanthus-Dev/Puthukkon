using System;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK215: System.Web in class libraries → abstractions.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK215_SystemWebLibraryAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK215)
{
    private static readonly string[] WebTypes =
    [
        "System.Web.HttpApplication", "System.Web.UI.Page", "System.Web.Http.ApiController", "System.Web.Mvc.ControllerBase", "System.Web.Services.WebService",
    ];

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("System.Web.HttpContext"))
            return;

        var webTypes = WebTypes.Select(capabilities.GetType).OfType<INamedTypeSymbol>().ToList();
        var isWebApplication = new Lazy<bool>(() => context.Compilation.GetSymbolsWithName(_ => true, SymbolFilter.Type).OfType<INamedTypeSymbol>()
            .Any(t => webTypes.Any(w => t.IsOrInherits(w) && !t.Is(w))));
        context.RegisterSemanticModelAction(c =>
        {
            var root = c.SemanticModel.SyntaxTree.GetRoot(c.CancellationToken);
            var directive = root.DescendantNodes(n => n is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax).OfType<UsingDirectiveSyntax>()
                .FirstOrDefault(u => u.Alias is null && u.Name?.ToString() is { } name && (name == "System.Web" || name.StartsWith("System.Web.", StringComparison.Ordinal)));
            if (directive is null || isWebApplication.Value)
                return;

            foreach (var name in root.DescendantNodes().OfType<SimpleNameSyntax>())
            {
                if (name.Parent is not (UsingDirectiveSyntax or QualifiedNameSyntax { Parent: UsingDirectiveSyntax })
                    && c.SemanticModel.GetSymbolInfo(name, c.CancellationToken).Symbol is INamedTypeSymbol { Name: not "HttpUtility" } type && type.IsInNamespace("System.Web"))
                {
                    c.ReportDiagnostic(Finding(directive.GetLocation(), null, [type.Name]));
                    return;
                }
            }
        });
    }
}
