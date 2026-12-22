using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Guards;

/// <summary>Fixes PTK023: Custom Guard.NotNull helpers → built-in throw helpers.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK023_CustomGuardHelperCodeFix)), Shared]
public sealed class PTK023_CustomGuardHelperCodeFix() : PuthukkonCodeFixProvider("PTK023", FixResources.PTK023_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var target = context.Member("System", diagnostic.Properties[DiagnosticProperties.Key]!, SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!));
        var arguments = SyntaxFactory.ParseArgumentList("(" + diagnostic.Properties[DiagnosticProperties.Extra] + ")");
        context.Editor.ReplaceNode(call, SyntaxFactory.InvocationExpression(target, arguments).WithTriviaFrom(call));
    }
}
