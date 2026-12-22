using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK109: Simple controllers → Minimal APIs.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK109_SimpleControllerAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK109)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("Microsoft.AspNetCore.Builder.EndpointRouteBuilderExtensions", "MapGroup") || capabilities.GetType("Microsoft.AspNetCore.Mvc.ControllerBase") is not { } controller
            || capabilities.GetType("Microsoft.AspNetCore.Mvc.ApiControllerAttribute") is not { } attribute)
        {
            return;
        }

        context.RegisterSyntaxNodeAction(
            c =>
            {
                var type = (ClassDeclarationSyntax)c.Node;
                var actions = type.Members.OfType<MethodDeclarationSyntax>().ToList();
                if (actions.Count == 0 || !actions.All(m => m.ExpressionBody is not null || m.Body?.Statements.Count <= 1)
                    || c.SemanticModel.GetDeclaredSymbol(type, c.CancellationToken) is not { } symbol || !symbol.IsOrInherits(controller) || !symbol.GetAttributes().Any(a => a.AttributeClass.Is(attribute)))
                {
                    return;
                }

                c.ReportDiagnostic(Finding(type.Identifier.GetLocation(), null, [symbol.Name]));
            },
            SyntaxKind.ClassDeclaration);
    }
}
