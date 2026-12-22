using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Mvvm;

/// <summary>Fixes PTK043: Dispatcher.Invoke(new Action(...)) → await Dispatcher.InvokeAsync(...).</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK043_DispatcherInvokeCodeFix)), Shared]
public sealed class PTK043_DispatcherInvokeCodeFix() : PuthukkonCodeFixProvider("PTK043", FixResources.PTK043_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        // Invoke(Delegate) returns object, or nothing worth keeping; the generic form returns the value.
        context.Editor.ReplaceNode(call, (current, _) =>
        {
            var invocation = (InvocationExpressionSyntax)current;
            var work = SyntaxQueries.Unwrap(invocation.ArgumentList.Arguments[0].Expression);
            if (work is ObjectCreationExpressionSyntax { ArgumentList.Arguments: { Count: 1 } wrapped })
                work = wrapped[0].Expression;
            else if (work is CastExpressionSyntax cast)
                work = SyntaxQueries.Unwrap(cast.Expression);
            var target = ((MemberAccessExpressionSyntax)invocation.Expression).WithName(SyntaxFactory.IdentifierName("InvokeAsync"));
            return FixSyntax.Await(SyntaxFactory.InvocationExpression(target, FixSyntax.Arguments(work)), call.Parent, call);
        });
    }
}
