using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Async;

/// <summary>Fixes PTK014: Task.WaitAll / WaitAny in async methods → await Task.WhenAll / WhenAny.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK014_WaitAllCodeFix)), Shared]
public sealed class PTK014_WaitAllCodeFix() : PuthukkonCodeFixProvider("PTK014", FixResources.PTK014_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var target = context.ImportedMember("System.Threading.Tasks", "Task", SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!));
        context.Editor.ReplaceNode(call, (current, _) =>
            FixSyntax.Await(SyntaxFactory.InvocationExpression(target, ((InvocationExpressionSyntax)current).ArgumentList), call.Parent, call));
    }
}
