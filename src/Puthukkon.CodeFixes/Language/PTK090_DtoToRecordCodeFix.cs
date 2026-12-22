using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Language;

/// <summary>Fixes PTK090: rewrites the class as a positional record.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK090_DtoToRecordCodeFix)), Shared]
public sealed class PTK090_DtoToRecordCodeFix() : PuthukkonCodeFixProvider("PTK090", FixResources.PTK090_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        if (node.FirstAncestorOrSelf<ClassDeclarationSyntax>() is not { } type
            || RecordCandidate.TryMatch(type, context.Model, context.CancellationToken) is not { } candidate)
        {
            return;
        }

        var comma = SyntaxFactory.Token(SyntaxFactory.TriviaList(), SyntaxKind.CommaToken, SyntaxFactory.TriviaList(SyntaxFactory.Space));
        var parameters = SyntaxFactory.SeparatedList(
            candidate.Properties.Select(p => SyntaxFactory.Parameter(p.Identifier.WithoutTrivia())
                .WithType(p.Type.WithoutTrivia().WithTrailingTrivia(SyntaxFactory.Space))),
            Enumerable.Repeat(comma, candidate.Properties.Count - 1));

        var record = SyntaxFactory.RecordDeclaration(
            SyntaxFactory.Token(SyntaxFactory.TriviaList(), SyntaxKind.RecordKeyword, SyntaxFactory.TriviaList(SyntaxFactory.Space)),
            type.Identifier.WithTrailingTrivia())
            .WithAttributeLists(type.AttributeLists)
            .WithModifiers(type.Modifiers)
            .WithTypeParameterList(type.TypeParameterList?.WithoutTrivia())
            .WithParameterList(SyntaxFactory.ParameterList(parameters))
            .WithConstraintClauses(SyntaxFactory.List(type.ConstraintClauses.Select(c => c.WithoutTrivia().WithLeadingTrivia(SyntaxFactory.Space))))
            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken))
            .WithLeadingTrivia(type.GetLeadingTrivia())
            .WithTrailingTrivia(type.GetTrailingTrivia());
        context.Editor.ReplaceNode(type, record);
    }
}
