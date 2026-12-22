using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core;

/// <summary>Turns a <c>string.Format</c> literal and its values into an interpolated string (PTK093).</summary>
public static class InterpolatedText
{
    /// <summary>
    /// Returns the source text of the interpolated string, or null when evaluation could change or the result would not
    /// compile in every C# version.
    /// </summary>
    /// <param name="literal">The format as written, with quotes.</param>
    /// <param name="values">The values, first one is <c>{0}</c>.</param>
    public static string? TryCreate(string literal, IReadOnlyList<ExpressionSyntax> values)
    {
        // Raw and UTF-8 literals have their own rules for braces.
        if (literal.StartsWith("\"\"\"", System.StringComparison.Ordinal) || !literal.EndsWith("\"", System.StringComparison.Ordinal) || values.Any(IsTooComplex))
            return null;

        var result = new StringBuilder("$");
        var order = new List<int>();
        for (var i = 0; i < literal.Length; i++)
        {
            var c = literal[i];
            if (c is not ('{' or '}'))
            {
                result.Append(c);
                continue;
            }

            if (i + 1 < literal.Length && literal[i + 1] == c)
            {
                result.Append(c).Append(c);
                i++;
                continue;
            }

            var end = literal.IndexOf('}', i);
            if (c == '}' || end < 0)
                return null;

            var hole = literal.Substring(i + 1, end - i - 1);
            var digits = new string(hole.TakeWhile(char.IsDigit).ToArray());
            if (!int.TryParse(digits, out var index) || index >= values.Count || hole.IndexOf('\\') >= 0 || hole.IndexOf('{') >= 0)
                return null;

            var value = values[index].WithoutTrivia();
            var text = value.ToString();
            if (value is ConditionalExpressionSyntax or AssignmentExpressionSyntax or AnonymousFunctionExpressionSyntax || value.DescendantNodesAndSelf().OfType<AliasQualifiedNameSyntax>().Any())
                text = "(" + text + ")";
            result.Append('{').Append(text).Append(hole, digits.Length, hole.Length - digits.Length).Append('}');
            order.Add(index);
            i = end;
        }

        // Values with side effects must run once and in the same order.
        var isInOrder = order.SequenceEqual(Enumerable.Range(0, values.Count));
        return isInOrder || values.All(v => ThrowGuard.IsSimpleValue(v) || v is LiteralExpressionSyntax) ? result.ToString() : null;
    }

    private static bool IsTooComplex(ExpressionSyntax value) =>
        value.DescendantTokens().Any(t => t.IsKind(SyntaxKind.StringLiteralToken) || t.IsKind(SyntaxKind.InterpolatedStringStartToken) || t.IsKind(SyntaxKind.CharacterLiteralToken)
            || t.IsKind(SyntaxKind.InterpolatedVerbatimStringStartToken) || t.ValueText == "Format")
        || value.DescendantTrivia().Any(t => t.IsKind(SyntaxKind.EndOfLineTrivia) || t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia));
}
