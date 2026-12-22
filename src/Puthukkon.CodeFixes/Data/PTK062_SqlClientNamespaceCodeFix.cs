using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Data;

/// <summary>Fixes PTK062: System.Data.SqlClient → Microsoft.Data.SqlClient.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK062_SqlClientNamespaceCodeFix)), Shared]
public sealed class PTK062_SqlClientNamespaceCodeFix() : PuthukkonCodeFixProvider("PTK062", FixResources.PTK062_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var name = node.FirstAncestorOrSelf<UsingDirectiveSyntax>()!.Name!;
        context.Editor.ReplaceNode(name, SyntaxFactory.ParseName("Microsoft.Data.SqlClient").WithTriviaFrom(name));
    }
}
