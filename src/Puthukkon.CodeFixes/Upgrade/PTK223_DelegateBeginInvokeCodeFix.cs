using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.CodeFixes.Upgrade;

/// <summary>Fixes PTK223: Delegate.BeginInvoke → Task.Run.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK223_DelegateBeginInvokeCodeFix)), Shared]
public sealed class PTK223_DelegateBeginInvokeCodeFix() : PuthukkonCodeFixProvider("PTK223", FixResources.PTK223_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var arguments = call.ArgumentList.Arguments;
        var work = SyntaxFactory.InvocationExpression(
            ((MemberAccessExpressionSyntax)call.Expression).Expression.WithoutTrivia(), FixSyntax.Arguments(arguments.Take(arguments.Count - 2).Select(a => a.WithoutTrivia())));
        var lambda = SyntaxFactory.ParseExpression($"() => {work}");
        var target = context.ImportedMember("System.Threading.Tasks", "Task", SyntaxFactory.IdentifierName("Run"));
        context.Editor.ReplaceNode(call, SyntaxFactory.InvocationExpression(target, FixSyntax.Arguments(lambda)).WithTriviaFrom(call));
    }
}
