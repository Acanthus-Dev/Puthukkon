using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Concurrency;

/// <summary>Fixes PTK082: new Thread / ThreadPool.QueueUserWorkItem → Task.Run.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK082_ThreadForShortWorkCodeFix)), Shared]
public sealed class PTK082_ThreadForShortWorkCodeFix() : PuthukkonCodeFixProvider("PTK082", FixResources.PTK082_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>(i => i.ArgumentList.Arguments.Count == 1 && i.ArgumentList.Arguments[0].Expression is LambdaExpressionSyntax)!;
        var target = context.ImportedMember("System.Threading.Tasks", "Task", SyntaxFactory.IdentifierName("Run"));
        context.TrimUsing("System.Threading");
        context.Editor.ReplaceNode(call, (current, _) =>
        {
            var lambda = (LambdaExpressionSyntax)((InvocationExpressionSyntax)current).ArgumentList.Arguments[0].Expression;
            var action = SyntaxFactory.ParenthesizedLambdaExpression(
                lambda.AsyncKeyword, SyntaxFactory.ParameterList().WithTrailingTrivia(SyntaxFactory.Space), lambda.ArrowToken, lambda.Body);
            return SyntaxFactory.InvocationExpression(target, FixSyntax.Arguments(action)).WithTriviaFrom(call);
        });
    }
}
