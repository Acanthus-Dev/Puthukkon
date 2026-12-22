using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Testing;

/// <summary>Fixes PTK191: MSTest asserts → xUnit asserts.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK191_MsTestAssertCodeFix)), Shared]
public sealed class PTK191_MsTestAssertCodeFix() : PuthukkonCodeFixProvider("PTK191", FixResources.PTK191_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        // Both libraries have a class called Assert, so the name stays qualified until the MSTest using is gone.
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        context.TrimUsing("Microsoft.VisualStudio.TestTools.UnitTesting");
        context.Editor.ReplaceNode(call.Expression, context.Member("Xunit", "Assert", SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!)).WithTriviaFrom(call.Expression));
    }
}
