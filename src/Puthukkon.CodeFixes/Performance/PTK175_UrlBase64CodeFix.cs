using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.CodeFixes.Performance;

/// <summary>Fixes PTK175: Hand-made URL-safe Base64 → Base64Url.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK175_UrlBase64CodeFix)), Shared]
public sealed class PTK175_UrlBase64CodeFix() : PuthukkonCodeFixProvider("PTK175", FixResources.PTK175_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var chain = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var convert = chain;
        while (convert.Expression is MemberAccessExpressionSyntax { Expression: InvocationExpressionSyntax inner })
            convert = inner;

        var target = context.ImportedMember("System.Buffers.Text", "Base64Url", SyntaxFactory.IdentifierName("EncodeToString"));
        context.Editor.ReplaceNode(chain, SyntaxFactory.InvocationExpression(target, convert.ArgumentList.WithTrailingTrivia()).WithTriviaFrom(chain));
    }
}
