using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Async;

/// <summary>Fixes PTK013: <c>Task.Factory.StartNew(f)</c> → <c>Task.Run(f)</c>, dropping a following <c>Unwrap()</c>.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK013_StartNewCodeFix)), Shared]
public sealed class PTK013_StartNewCodeFix() : PuthukkonCodeFixProvider("PTK013", FixResources.PTK013_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var unwrap = diagnostic.Properties[DiagnosticProperties.Fix] == "Unwrap";
        var replaced = unwrap ? (InvocationExpressionSyntax)call.Parent!.Parent! : call;
        var name = (SimpleNameSyntax)((MemberAccessExpressionSyntax)call.Expression).Name.WithoutTrivia();
        // StartNew<Task>(...) becomes Run(...): the type argument would now mean Task<Task>.
        var run = name is GenericNameSyntax generic && !IsAsync(call, context)
            ? (SimpleNameSyntax)generic.WithIdentifier(SyntaxFactory.Identifier("Run"))
            : SyntaxFactory.IdentifierName("Run");
        var target = context.ImportedMember("System.Threading.Tasks", "Task", run);

        context.Editor.ReplaceNode(replaced, (current, _) =>
        {
            var inner = (InvocationExpressionSyntax)current;
            if (unwrap)
                inner = (InvocationExpressionSyntax)((MemberAccessExpressionSyntax)inner.Expression).Expression;
            return SyntaxFactory.InvocationExpression(target, inner.ArgumentList.WithTrailingTrivia()).WithTriviaFrom(replaced);
        });
    }

    private static bool IsAsync(InvocationExpressionSyntax call, FixContext context) =>
        context.Model.GetSymbolInfo(call, context.CancellationToken).Symbol is IMethodSymbol method
        && method.TypeArguments.FirstOrDefault().IsTaskLike();
}
