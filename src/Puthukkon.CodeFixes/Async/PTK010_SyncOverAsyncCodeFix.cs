using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Async;

/// <summary>Fixes PTK010: awaits the task, and turns private methods with awaitable callers into async methods.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK010_SyncOverAsyncCodeFix)), Shared]
public sealed class PTK010_SyncOverAsyncCodeFix() : PuthukkonCodeFixProvider("PTK010", FixResources.PTK010_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var blocking = node.FirstAncestorOrSelf<ExpressionSyntax>(e => e.Span == diagnostic.Location.SourceSpan)!;
        AwaitInPlace(context, blocking, Operand);

        if (diagnostic.Properties[DiagnosticProperties.Fix] != "MakeAsync"
            || AsyncContext.EnclosingFunction(blocking) is not MethodDeclarationSyntax method || !context.Once(method))
        {
            return;
        }

        foreach (var caller in AsyncConversion.CallersToAwait(method, context.Model, context.CancellationToken) ?? [])
        {
            if (context.Once(caller))
                AwaitInPlace(context, caller, e => e);
        }

        var returnType = method.ReturnType is PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.VoidKeyword }
            ? "Task"
            : $"Task<{method.ReturnType.WithoutTrivia()}>";
        var task = context.TypeName("System.Threading.Tasks", returnType);
        context.Editor.ReplaceNode(method, (current, _) =>
        {
            var m = (MethodDeclarationSyntax)current;
            return m.WithReturnType(task.WithTriviaFrom(m.ReturnType)).WithModifiers(FixSyntax.AddModifier(m.Modifiers, SyntaxKind.AsyncKeyword));
        });
    }

    private static void AwaitInPlace(FixContext context, ExpressionSyntax original, System.Func<ExpressionSyntax, ExpressionSyntax> operand) =>
        context.Editor.ReplaceNode(original, (current, _) => FixSyntax.Await(operand((ExpressionSyntax)current), original.Parent, original));

    private static ExpressionSyntax Operand(ExpressionSyntax blocking)
    {
        // x.Result | x.Wait() | x.GetAwaiter().GetResult()
        var access = (MemberAccessExpressionSyntax)(blocking is InvocationExpressionSyntax call ? call.Expression : blocking);
        return access.Expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "GetAwaiter" } getAwaiter }
            && access.Name.Identifier.ValueText == "GetResult"
            ? getAwaiter.Expression
            : access.Expression;
    }
}
