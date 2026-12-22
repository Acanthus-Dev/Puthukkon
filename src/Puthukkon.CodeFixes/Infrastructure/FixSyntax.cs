using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;

namespace Puthukkon.CodeFixes;

/// <summary>Syntax building blocks shared by the fixes.</summary>
internal static class FixSyntax
{
    /// <summary>
    /// Gives <paramref name="replacement"/> the outer trivia of <paramref name="original"/> and hoists comments from
    /// inside the original above it, so no comment is lost.
    /// </summary>
    public static T KeepComments<T>(T replacement, SyntaxNode original, params SyntaxNode[] alreadyKept)
        where T : SyntaxNode
    {
        var leading = original.GetLeadingTrivia();
        var inner = InnerComments(original, alreadyKept);
        if (inner.Count > 0)
        {
            var indent = leading.LastOrDefault();
            var indentation = indent.IsKind(SyntaxKind.WhitespaceTrivia) ? SyntaxFactory.TriviaList(indent) : SyntaxFactory.TriviaList();
            var newline = original.SyntaxTree.GetRoot().DescendantTrivia().FirstOrDefault(t => t.IsKind(SyntaxKind.EndOfLineTrivia));
            if (!newline.IsKind(SyntaxKind.EndOfLineTrivia))
                newline = SyntaxFactory.LineFeed;
            foreach (var comment in inner)
                leading = leading.Add(comment).Add(newline).AddRange(indentation);
        }

        return replacement.WithLeadingTrivia(leading).WithTrailingTrivia(original.GetTrailingTrivia());
    }

    /// <summary>Comments inside a node, excluding its own leading and trailing trivia and the nodes already copied.</summary>
    public static List<SyntaxTrivia> InnerComments(SyntaxNode node, params SyntaxNode[] except)
    {
        var first = node.GetFirstToken();
        var last = node.GetLastToken();
        return node.DescendantTrivia()
            .Where(IsComment)
            .Where(t => !(t.Token == first && t.SpanStart < first.SpanStart) && !(t.Token == last && t.SpanStart > last.SpanStart))
            .Where(t => !except.Any(e => e.Span.Contains(t.Span)))
            .ToList();
    }

    public static bool IsComment(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
        || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia);

    /// <summary>Leading comments of removed statements, for the statement that replaces them.</summary>
    public static SyntaxTriviaList MergeLeading(IEnumerable<SyntaxNode> nodes)
    {
        var result = SyntaxFactory.TriviaList();
        var isFirst = true;
        foreach (var node in nodes)
        {
            var leading = node.GetLeadingTrivia();
            if (isFirst)
            {
                result = leading;
                isFirst = false;
            }
            else if (leading.Any(IsComment))
            {
                // The indentation of the previous statement is already there.
                result = result.AddRange(leading.SkipWhile(t => t.IsKind(SyntaxKind.EndOfLineTrivia) || t.IsKind(SyntaxKind.WhitespaceTrivia)));
            }
        }

        return result;
    }

    /// <summary>Wraps in <c>await</c>, with parentheses when the surrounding expression needs them.</summary>
    public static ExpressionSyntax Await(ExpressionSyntax operand, SyntaxNode? parent, SyntaxNode original)
    {
        ExpressionSyntax result = SyntaxFactory.AwaitExpression(
            SyntaxFactory.Token(SyntaxFactory.TriviaList(), SyntaxKind.AwaitKeyword, SyntaxFactory.TriviaList(SyntaxFactory.Space)),
            operand.WithoutTrivia());
        var needsParentheses = parent switch
        {
            MemberAccessExpressionSyntax m => m.Expression == original,
            ElementAccessExpressionSyntax e => e.Expression == original,
            ConditionalAccessExpressionSyntax c => c.Expression == original,
            InvocationExpressionSyntax i => i.Expression == original,
            PostfixUnaryExpressionSyntax => true,
            _ => false,
        };
        if (needsParentheses)
            result = SyntaxFactory.ParenthesizedExpression(result);
        return result.WithTriviaFrom(original);
    }

    /// <summary>An argument list with comma separators followed by one space.</summary>
    public static ArgumentListSyntax Arguments(params ExpressionSyntax?[] expressions) =>
        Arguments(expressions.Where(e => e is not null).Select(e => SyntaxFactory.Argument(e!.WithoutTrivia())));

    public static ArgumentListSyntax Arguments(IEnumerable<ArgumentSyntax> arguments)
    {
        var list = arguments.ToList();
        var comma = SyntaxFactory.Token(SyntaxFactory.TriviaList(), SyntaxKind.CommaToken, SyntaxFactory.TriviaList(SyntaxFactory.Space));
        return SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(list, Enumerable.Repeat(comma, System.Math.Max(0, list.Count - 1))));
    }

    /// <summary><c>nameof(name)</c>.</summary>
    public static ExpressionSyntax NameOf(string name) => SyntaxFactory.ParseExpression($"nameof({name})");

    /// <summary>Adds a modifier with correct spacing, before <paramref name="before"/> when present, else at the end.</summary>
    public static SyntaxTokenList AddModifier(SyntaxTokenList modifiers, SyntaxKind kind, params SyntaxKind[] before)
    {
        if (modifiers.Any(kind))
            return modifiers;
        var token = SyntaxFactory.Token(SyntaxFactory.TriviaList(), kind, SyntaxFactory.TriviaList(SyntaxFactory.Space));
        for (var i = 0; i < modifiers.Count; i++)
        {
            if (before.Contains(modifiers[i].Kind()))
            {
                var existing = modifiers[i];
                return modifiers.Replace(existing, existing.WithLeadingTrivia()).Insert(i, token.WithLeadingTrivia(existing.LeadingTrivia));
            }
        }

        return modifiers.Add(token);
    }

    /// <summary>Marks for formatting.</summary>
    public static T Formatted<T>(this T node)
        where T : SyntaxNode => node.WithAdditionalAnnotations(Formatter.Annotation);
}
