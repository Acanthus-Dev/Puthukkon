using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.CodeFixes.Data;

/// <summary>Fixes PTK152: ToList() before Where / Count / Any → query on IQueryable.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK152_EarlyToListCodeFix)), Shared]
public sealed class PTK152_EarlyToListCodeFix() : PuthukkonCodeFixProvider("PTK152", FixResources.PTK152_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var load = node.FirstAncestorOrSelf<InvocationExpressionSyntax>(i => i.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ToList" or "ToArray" })!;
        context.Editor.ReplaceNode(load, (current, _) =>
            ((MemberAccessExpressionSyntax)((InvocationExpressionSyntax)current).Expression).Expression.WithTriviaFrom(load));
    }
}
