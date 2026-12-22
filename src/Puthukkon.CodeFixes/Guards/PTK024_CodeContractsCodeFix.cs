using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Guards;

/// <summary>Fixes PTK024: Code Contracts → built-in throw helpers.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK024_CodeContractsCodeFix)), Shared]
public sealed class PTK024_CodeContractsCodeFix() : PuthukkonCodeFixProvider("PTK024", FixResources.PTK024_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        context.TrimUsing("System.Diagnostics.Contracts");
        context.Editor.ReplaceNode(call, SyntaxFactory.InvocationExpression(
            context.Member("System", "ArgumentNullException", SyntaxFactory.IdentifierName("ThrowIfNull")),
            FixSyntax.Arguments(SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!))).WithTriviaFrom(call));
    }
}
