using System.Composition;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Security;

/// <summary>Fixes PTK242: RNGCryptoServiceProvider → RandomNumberGenerator.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK242_CryptoRandomCodeFix)), Shared]
public sealed class PTK242_CryptoRandomCodeFix() : PuthukkonCodeFixProvider("PTK242", FixResources.PTK242_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var creation = node.FirstAncestorOrSelf<ObjectCreationExpressionSyntax>()!;
        if (creation.Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Type: { IsVar: false } type } } }
            && context.Model.GetTypeInfo(type, context.CancellationToken).Type?.Name == "RNGCryptoServiceProvider")
        {
            context.Editor.ReplaceNode(type, context.TypeName("System.Security.Cryptography", "RandomNumberGenerator").WithTriviaFrom(type));
        }

        context.Editor.ReplaceNode(creation, SyntaxFactory.InvocationExpression(
            context.ImportedMember("System.Security.Cryptography", "RandomNumberGenerator", SyntaxFactory.IdentifierName("Create"))).WithTriviaFrom(creation));
    }
}
