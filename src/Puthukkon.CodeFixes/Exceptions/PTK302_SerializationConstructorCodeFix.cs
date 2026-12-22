using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Exceptions;

/// <summary>Fixes PTK302: Exception serialization constructors → remove.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK302_SerializationConstructorCodeFix)), Shared]
public sealed class PTK302_SerializationConstructorCodeFix() : PuthukkonCodeFixProvider("PTK302", FixResources.PTK302_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var constructor = node.FirstAncestorOrSelf<ConstructorDeclarationSyntax>()!;
        var type = (TypeDeclarationSyntax)constructor.Parent!;
        context.TrimUsing("System.Runtime.Serialization");
        context.Editor.RemoveNode(constructor, SyntaxRemoveOptions.KeepNoTrivia);
        context.Editor.ReplaceNode(type, (current, _) => current.WithAdditionalAnnotations(FixSyntax.TidyFirstMember));
    }
}
