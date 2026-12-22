using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.CodeFixes.Web;

/// <summary>Fixes PTK104: Manual ModelState check → automatic validation by [ApiController].</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK104_ModelStateCheckCodeFix)), Shared]
public sealed class PTK104_ModelStateCheckCodeFix() : PuthukkonCodeFixProvider("PTK104", FixResources.PTK104_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var check = node.FirstAncestorOrSelf<IfStatementSyntax>()!;
        if (((BlockSyntax)check.Parent!).Statements.Count > 1)
        {
            // Comments above the check stay with the next statement; the blank line after it goes.
            var next = ((BlockSyntax)check.Parent!).Statements[1];
            context.Editor.ReplaceNode(next, (current, _) => current.WithLeadingTrivia(
                check.GetLeadingTrivia().Any(FixSyntax.IsComment) || !next.GetLeadingTrivia().Any(FixSyntax.IsComment)
                    ? FixSyntax.MergeLeading([check, next])
                    : next.GetLeadingTrivia().SkipWhile(t => t.IsKind(SyntaxKind.EndOfLineTrivia))));
        }

        context.Editor.RemoveNode(check, SyntaxRemoveOptions.KeepNoTrivia);
    }
}
