using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Http;

/// <summary>Fixes PTK008: Authorization header as a string → AuthenticationHeaderValue.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK008_AuthorizationHeaderCodeFix)), Shared]
public sealed class PTK008_AuthorizationHeaderCodeFix() : PuthukkonCodeFixProvider("PTK008", FixResources.PTK008_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var target = ((MemberAccessExpressionSyntax)call.Expression).WithName(SyntaxFactory.IdentifierName("Authorization"));
        var value = SyntaxFactory.ParseExpression(diagnostic.Properties[DiagnosticProperties.Extra]!);
        var header = SyntaxFactory.ObjectCreationExpression(
            context.TypeName("System.Net.Http.Headers", "AuthenticationHeaderValue"), FixSyntax.Arguments(FixText.Literal(diagnostic.Properties[DiagnosticProperties.Name]!), value), null)
            .WithNewKeyword(SyntaxFactory.Token(SyntaxKind.NewKeyword).WithTrailingTrivia(SyntaxFactory.Space));
        context.Editor.ReplaceNode(call, SyntaxFactory.AssignmentExpression(
            SyntaxKind.SimpleAssignmentExpression, target.WithTrailingTrivia(SyntaxFactory.Space),
            SyntaxFactory.Token(SyntaxKind.EqualsToken).WithTrailingTrivia(SyntaxFactory.Space), header).WithTriviaFrom(call));
    }
}
