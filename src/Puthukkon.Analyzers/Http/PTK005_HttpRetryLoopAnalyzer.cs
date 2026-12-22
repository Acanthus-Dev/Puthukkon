using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Http;

/// <summary>PTK005: hand-written retry loop around HTTP calls → resilience handler.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK005_HttpRetryLoopAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK005)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("System.Net.Http.HttpClient"))
            return;

        var hasPackage = capabilities.HasType("Microsoft.Extensions.DependencyInjection.ResilienceHttpClientBuilderExtensions");
        context.RegisterSyntaxNodeAction(
            c =>
            {
                if (!IsRetryLoop(c.Node, c))
                    return;

                c.ReportDiagnostic(Finding(
                    c.Node.GetFirstToken().GetLocation(), null,
                    [hasPackage ? Suffix.None : Suffix.AddPackage("Microsoft.Extensions.Http.Resilience")]));
            },
            SyntaxKind.ForStatement, SyntaxKind.WhileStatement, SyntaxKind.DoStatement);
    }

    private static bool IsRetryLoop(SyntaxNode loop, SyntaxNodeAnalysisContext context)
    {
        var body = loop switch
        {
            ForStatementSyntax f => f.Statement,
            WhileStatementSyntax w => w.Statement,
            DoStatementSyntax d => d.Statement,
            _ => null,
        };
        if (body is null)
            return false;

        var attempt = SyntaxQueries.Statements(body).OfType<TryStatementSyntax>().FirstOrDefault(t => t.Catches.Count > 0);
        if (attempt is null)
            return false;

        // Success leaves the loop: that separates a retry from a polling loop.
        var leaves = attempt.Block.DescendantNodes(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or SwitchStatementSyntax))
            .Any(n => n is ReturnStatementSyntax or BreakStatementSyntax);
        return leaves
            && Calls(attempt.Block, context, m => m.ContainingType.IsNamed("System.Net.Http", "HttpClient") || m.ContainingType.IsNamed("System.Net.Http.Json", "HttpClientJsonExtensions"))
            && Calls(body, context, m => m.Name == "Delay" && m.ContainingType.IsTaskLike() || m.Name == "Sleep" && m.ContainingType.IsNamed("System.Threading", "Thread"));
    }

    private static bool Calls(SyntaxNode scope, SyntaxNodeAnalysisContext context, System.Func<IMethodSymbol, bool> predicate) =>
        scope.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Any(i => context.SemanticModel.GetSymbolInfo(i, context.CancellationToken).Symbol is IMethodSymbol m && predicate(m.ReducedFrom ?? m));
}
