using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Guards;

/// <summary>Shared rewrite of PTK020–PTK022: a guard statement becomes one call to a throw helper.</summary>
public abstract class ThrowHelperCodeFix(string ruleId, string title, string exceptionType) : PuthukkonCodeFixProvider(ruleId, title)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var helper = SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!);
        var arguments = SyntaxFactory.ParseArgumentList("(" + diagnostic.Properties[DiagnosticProperties.Extra] + ")");
        var call = SyntaxFactory.ExpressionStatement(
            SyntaxFactory.InvocationExpression(context.Member("System", exceptionType, helper), arguments));

        if (diagnostic.Properties[DiagnosticProperties.Fix] == "Coalesce")
            SplitCoalesce(context, node, call);
        else if (node.FirstAncestorOrSelf<IfStatementSyntax>() is { } guard)
            context.Editor.ReplaceNode(guard, FixSyntax.KeepComments(call, guard));
    }

    private static void SplitCoalesce(FixContext context, SyntaxNode node, ExpressionStatementSyntax call)
    {
        if (node.FirstAncestorOrSelf<BinaryExpressionSyntax>(b => b.IsKind(SyntaxKind.CoalesceExpression)) is not { } coalesce
            || coalesce.FirstAncestorOrSelf<StatementSyntax>() is not { } statement)
        {
            throw new InvalidOperationException("The '?? throw' expression moved.");
        }

        var guard = FixSyntax.KeepComments(call, statement).WithTrailingTrivia(SyntaxFactory.ElasticLineFeed).Formatted();
        context.Editor.InsertBefore(statement, guard);
        context.Editor.ReplaceNode(statement, statement
            .ReplaceNode(coalesce, coalesce.Left.WithTrailingTrivia())
            .WithLeadingTrivia(SyntaxFactory.ElasticMarker)
            .Formatted());
    }
}
