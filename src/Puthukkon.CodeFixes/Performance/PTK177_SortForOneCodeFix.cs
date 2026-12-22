using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Performance;

/// <summary>Fixes PTK177: OrderBy().First() / GroupBy().Select(First) → MinBy / MaxBy / DistinctBy.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK177_SortForOneCodeFix)), Shared]
public sealed class PTK177_SortForOneCodeFix() : PuthukkonCodeFixProvider("PTK177", FixResources.PTK177_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var name = SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!);
        context.Editor.ReplaceNode(call, (current, _) =>
        {
            var inner = (InvocationExpressionSyntax)((MemberAccessExpressionSyntax)((InvocationExpressionSyntax)current).Expression).Expression;
            return inner.WithExpression(((MemberAccessExpressionSyntax)inner.Expression).WithName(name)).WithTriviaFrom(call);
        });
    }
}
