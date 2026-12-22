using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Async;

/// <summary>PTK018: Polling loop with Task.Delay → PeriodicTimer.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK018_PollingLoopAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK018)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("System.Threading.PeriodicTimer"))
            return;

        var task = capabilities.GetType("System.Threading.Tasks.Task");
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var (condition, body, keyword) = c.Node switch
                {
                    WhileStatementSyntax w => (w.Condition, w.Statement, w.WhileKeyword),
                    ForStatementSyntax f => (f.Condition, f.Statement, f.ForKeyword),
                    _ => default,
                };
                if (!IsEndless(condition) || body is not BlockSyntax block || !block.Statements.Any(IsDelay) || CanEndEarly(block))
                    return;

                c.ReportDiagnostic(Finding(keyword.GetLocation(), null, []));

                bool IsDelay(StatementSyntax statement) =>
                    statement is ExpressionStatementSyntax { Expression: AwaitExpressionSyntax { Expression: InvocationExpressionSyntax call } }
                    && c.SemanticModel.GetSymbolInfo(call, c.CancellationToken).Symbol is IMethodSymbol { Name: "Delay" } method && method.ContainingType.Is(task);
            },
            SyntaxKind.WhileStatement, SyntaxKind.ForStatement);
    }

    private static bool IsEndless(ExpressionSyntax? condition) => condition is null || SyntaxQueries.Unwrap(condition) switch
    {
        LiteralExpressionSyntax literal => literal.IsKind(SyntaxKind.TrueLiteralExpression),
        PrefixUnaryExpressionSyntax { Operand: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "IsCancellationRequested" } } not => not.IsKind(SyntaxKind.LogicalNotExpression),
        _ => false,
    };

    private static bool CanEndEarly(BlockSyntax body) =>
        body.DescendantNodes(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or SwitchStatementSyntax))
            .Any(n => n is BreakStatementSyntax or ReturnStatementSyntax or YieldStatementSyntax);
}
