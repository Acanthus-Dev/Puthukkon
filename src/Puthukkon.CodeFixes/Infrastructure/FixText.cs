using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes;

/// <summary>Literals and names for generated code.</summary>
internal static class FixText
{
    /// <summary>A string literal with the needed escapes.</summary>
    public static LiteralExpressionSyntax Literal(string text) =>
        SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(text));

    /// <summary><paramref name="name"/>, or with a number when something around the position already has that name.</summary>
    public static string FreeName(SemanticModel model, int position, string name)
    {
        // Locals of nested blocks also conflict, so look at the whole member instead of only the scope.
        var member = Scope(model, position);
        var used = member.DescendantTokens().Where(t => t.IsKind(SyntaxKind.IdentifierToken)).Select(t => t.ValueText).ToImmutableHashSet();
        var candidate = name;
        for (var i = 2; used.Contains(candidate); i++)
            candidate = name + i;
        return candidate;
    }

    /// <summary>Same for a lambda parameter, which only must not hide something that is visible at the position.</summary>
    public static string FreeLambdaName(SemanticModel model, int position, string name)
    {
        var candidate = name;
        for (var i = 2; !model.LookupSymbols(position, name: candidate).IsEmpty; i++)
            candidate = name + i;
        return candidate;
    }

    private static SyntaxNode Scope(SemanticModel model, int position) =>
        SyntaxQueries.MemberScope(model.SyntaxTree.GetRoot().FindToken(position).Parent!);
}
