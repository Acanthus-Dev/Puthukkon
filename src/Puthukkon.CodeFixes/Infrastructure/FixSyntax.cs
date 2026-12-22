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

    /// <summary>Adds a modifier after the existing ones, keeping the trivia in front of the declaration intact.</summary>
    public static T WithModifier<T>(T member, SyntaxKind kind)
        where T : MemberDeclarationSyntax
    {
        if (member.Modifiers.Any(kind))
            return member;

        var token = SyntaxFactory.Token(SyntaxFactory.TriviaList(), kind, SyntaxFactory.TriviaList(SyntaxFactory.Space));
        if (member.Modifiers.Count > 0)
            return (T)member.WithModifiers(member.Modifiers.Add(token));

        // Without modifiers the indentation belongs to the return type or the class keyword.
        var next = member.AttributeLists.Count == 0
            ? member.GetFirstToken()
            : member.AttributeLists.Last().GetLastToken().GetNextToken();
        var leading = next.LeadingTrivia;
        member = member.ReplaceToken(next, next.WithLeadingTrivia());
        return (T)member.WithModifiers(SyntaxFactory.TokenList(token.WithLeadingTrivia(leading)));
    }

    /// <summary>Puts attribute lists in front of a member, below its comments, one per line.</summary>
    public static T WithAttributes<T>(T member, IEnumerable<string> attributes, SyntaxTrivia newline)
        where T : MemberDeclarationSyntax
    {
        var leading = member.GetLeadingTrivia();
        var last = leading.LastOrDefault();
        var indentation = last.IsKind(SyntaxKind.WhitespaceTrivia) ? SyntaxFactory.TriviaList(last) : SyntaxFactory.TriviaList();
        var lists = attributes
            .Select((text, i) => ((MemberDeclarationSyntax)SyntaxFactory.ParseMemberDeclaration($"[{text}] int x;")!).AttributeLists[0]
                .WithLeadingTrivia(i == 0 ? leading : indentation)
                .WithTrailingTrivia(newline))
            .ToList();
        member = member.WithLeadingTrivia(indentation);
        return (T)member.WithAttributeLists(SyntaxFactory.List(lists.Concat(member.AttributeLists)));
    }

    /// <summary>Marks types whose first members may have been removed; see <see cref="Tidy"/>.</summary>
    public static readonly SyntaxAnnotation TidyFirstMember = new("Puthukkon.TidyFirstMember");

    /// <summary>Drops the blank line that removed members leave behind after the opening brace.</summary>
    public static CompilationUnitSyntax Tidy(CompilationUnitSyntax root)
    {
        var members = root.GetAnnotatedNodes(TidyFirstMember).OfType<TypeDeclarationSyntax>()
            .Select(t => t.Members.FirstOrDefault()).OfType<MemberDeclarationSyntax>().ToList();
        return root.ReplaceNodes(members, (_, current) =>
        {
            var leading = current.GetLeadingTrivia();
            while (true)
            {
                var skip = leading.TakeWhile(t => t.IsKind(SyntaxKind.WhitespaceTrivia)).Count();
                if (skip >= leading.Count || !leading[skip].IsKind(SyntaxKind.EndOfLineTrivia))
                    return current.WithLeadingTrivia(leading);
                leading = SyntaxFactory.TriviaList(leading.Skip(skip + 1));
            }
        });
    }

    /// <summary>Lays out a block that wraps the statements of <paramref name="original"/> and gives it the same outer trivia.</summary>
    public static BlockSyntax NormalizeInner(this BlockSyntax block, BlockSyntax original) =>
        block.WithTriviaFrom(original).Formatted();

    /// <summary>The line break the document uses.</summary>
    public static SyntaxTrivia NewLine(SyntaxNode root)
    {
        var existing = root.DescendantTrivia().FirstOrDefault(t => t.IsKind(SyntaxKind.EndOfLineTrivia));
        return existing.IsKind(SyntaxKind.EndOfLineTrivia) ? existing : SyntaxFactory.LineFeed;
    }

    /// <summary>Marks for formatting.</summary>
    public static T Formatted<T>(this T node)
        where T : SyntaxNode => node.WithAdditionalAnnotations(Formatter.Annotation);
}
