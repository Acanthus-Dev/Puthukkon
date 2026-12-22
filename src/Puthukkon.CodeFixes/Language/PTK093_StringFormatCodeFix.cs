using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Language;

/// <summary>Fixes PTK093: string.Format → interpolated string.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK093_StringFormatCodeFix)), Shared]
public sealed class PTK093_StringFormatCodeFix() : PuthukkonCodeFixProvider("PTK093", FixResources.PTK093_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        // A nested string.Format makes the outer call unfixable, so calls never overlap.
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        context.Editor.ReplaceNode(call, SyntaxFactory.ParseExpression(diagnostic.Properties[DiagnosticProperties.Extra]!).WithTriviaFrom(call));
    }
}
