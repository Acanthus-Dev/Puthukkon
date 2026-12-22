using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes;

/// <summary>Fix for the rules built on the analyzer's async counterpart search: <c>x.Read()</c> → <c>await x.ReadAsync(token)</c>.</summary>
public abstract class AwaitCounterpartCodeFix(string ruleId, string title) : PuthukkonCodeFixProvider(ruleId, title)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var name = SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!);
        var token = diagnostic.Properties[DiagnosticProperties.Extra];
        context.Editor.ReplaceNode(call, (current, _) =>
        {
            var invocation = (InvocationExpressionSyntax)current;
            var arguments = invocation.ArgumentList;
            if (token is not null)
            {
                var list = arguments.Arguments;
                var argument = SyntaxFactory.Argument(SyntaxFactory.IdentifierName(token));
                arguments = arguments.WithArguments(list.Count == 0
                    ? list.Add(argument)
                    : SyntaxFactory.SeparatedList<ArgumentSyntax>(list.GetWithSeparators()
                        .Add(SyntaxFactory.Token(SyntaxKind.CommaToken).WithTrailingTrivia(SyntaxFactory.Space)).Add(argument)));
            }

            ExpressionSyntax target = invocation.Expression is MemberAccessExpressionSyntax access
                ? access.WithName(name.WithTriviaFrom(access.Name))
                : name;
            return FixSyntax.Await(SyntaxFactory.InvocationExpression(target, arguments), call.Parent, call);
        });
    }
}
