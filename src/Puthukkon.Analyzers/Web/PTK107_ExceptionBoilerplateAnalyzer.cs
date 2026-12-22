using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK107: try/catch in every action → IExceptionHandler + ProblemDetails.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK107_ExceptionBoilerplateAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK107)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("Microsoft.AspNetCore.Diagnostics.IExceptionHandler") || capabilities.GetType("Microsoft.AspNetCore.Mvc.ControllerBase") is not { } controller)
            return;

        var exception = capabilities.GetType("System.Exception");
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var type = (ClassDeclarationSyntax)c.Node;
                var wrapped = type.Members.OfType<MethodDeclarationSyntax>().Count(m => m.Modifiers.Any(SyntaxKind.PublicKeyword)
                    && m.Body?.Statements is { Count: 1 } statements && statements[0] is TryStatementSyntax t && t.Catches.LastOrDefault() is { Filter: null } last
                    && (last.Declaration is null || c.SemanticModel.GetTypeInfo(last.Declaration.Type, c.CancellationToken).Type.Is(exception)));
                if (wrapped >= 2 && c.SemanticModel.GetDeclaredSymbol(type, c.CancellationToken).IsOrInherits(controller))
                    c.ReportDiagnostic(Finding(type.Identifier.GetLocation(), null, [wrapped, type.Identifier.ValueText]));
            },
            SyntaxKind.ClassDeclaration);
    }
}
