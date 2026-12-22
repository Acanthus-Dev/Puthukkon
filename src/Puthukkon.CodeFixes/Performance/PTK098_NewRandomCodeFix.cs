using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.CodeFixes.Performance;

/// <summary>Fixes PTK098: new Random() → Random.Shared.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK098_NewRandomCodeFix)), Shared]
public sealed class PTK098_NewRandomCodeFix() : PuthukkonCodeFixProvider("PTK098", FixResources.PTK098_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var creation = node.FirstAncestorOrSelf<BaseObjectCreationExpressionSyntax>()!;
        SyntaxNode replaced = creation.Parent is ParenthesizedExpressionSyntax parenthesized ? parenthesized : creation;
        context.Editor.ReplaceNode(replaced, context.Member("System", "Random", SyntaxFactory.IdentifierName("Shared")).WithTriviaFrom(replaced));
    }
}
