using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Logging;

/// <summary>Fixes PTK071: moves the formatted values into template arguments.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK071_FormattedLogMessageCodeFix)), Shared]
public sealed class PTK071_FormattedLogMessageCodeFix() : PuthukkonCodeFixProvider("PTK071", FixResources.PTK071_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        // The span can belong to an argument and its expression at once.
        var argument = node.FirstAncestorOrSelf<ArgumentSyntax>(a => a.Expression.Span == diagnostic.Location.SourceSpan);
        if (argument?.Parent is not ArgumentListSyntax list
            || LogMessageTemplate.TryCreate(argument.Expression, context.Model, context.CancellationToken) is not { } template)
        {
            return;
        }

        var literal = SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(template.Text));
        var arguments = list.Arguments
            .Select(a => a == argument ? a.WithExpression(literal.WithTriviaFrom(argument.Expression)) : a)
            .Concat(template.Arguments.Select(a => SyntaxFactory.Argument(a)));
        var comma = SyntaxFactory.Token(SyntaxFactory.TriviaList(), SyntaxKind.CommaToken, SyntaxFactory.TriviaList(SyntaxFactory.Space));
        var separators = list.Arguments.GetSeparators().Concat(Enumerable.Repeat(comma, template.Arguments.Count));
        context.Editor.ReplaceNode(list, list.WithArguments(SyntaxFactory.SeparatedList(arguments, separators)));
    }
}
