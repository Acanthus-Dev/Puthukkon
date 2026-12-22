using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core;

/// <summary>Recognises tasks that have already completed, where <c>.Result</c> does not block.</summary>
public static class CompletedTasks
{
    /// <summary>True when the code around <paramref name="usage"/> shows that <paramref name="task"/> has completed.</summary>
    public static bool IsKnownComplete(ExpressionSyntax task, SyntaxNode usage, SemanticModel model, CancellationToken ct)
    {
        task = SyntaxQueries.Unwrap(task);
        if (model.GetSymbolInfo(task, ct).Symbol is not { } symbol || symbol is not (ILocalSymbol or IParameterSymbol or IFieldSymbol))
        {
            // Task.FromResult(x).Result never blocks.
            return task is InvocationExpressionSyntax i && model.GetSymbolInfo(i, ct).Symbol is IMethodSymbol { Name: "FromResult", ContainingType.Name: "Task" or "ValueTask" };
        }

        if (symbol is IParameterSymbol && IsContinuationParameter(symbol, model, ct))
            return true;

        var scope = SyntaxQueries.MemberScope(usage);
        if (symbol is ILocalSymbol local && IsWhenAnyResult(local, model, ct))
            return true;

        // Elements of a collection of tasks: enough that the method waited for a WhenAll/WaitAll before.
        var isElement = symbol is IParameterSymbol && !symbol.DeclaringSyntaxReferences.IsEmpty
                && symbol.DeclaringSyntaxReferences[0].GetSyntax(ct).FirstAncestorOrSelf<AnonymousFunctionExpressionSyntax>() is not null
            || symbol is ILocalSymbol && !symbol.DeclaringSyntaxReferences.IsEmpty
                && symbol.DeclaringSyntaxReferences[0].GetSyntax(ct) is ForEachStatementSyntax;

        foreach (var node in scope.DescendantNodes())
        {
            if (node.SpanStart >= usage.SpanStart)
                continue;

            switch (node)
            {
                case AwaitExpressionSyntax awaited:
                    if (Mentions(awaited.Expression, symbol, model, ct) && !IsInsideOtherCall(awaited.Expression, symbol, model, ct))
                        return true;
                    if (isElement && IsCombinator(awaited.Expression))
                        return true;
                    break;
                case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "WaitAll" or "Wait" } access } wait:
                    if (isElement && access.Name.Identifier.ValueText == "WaitAll")
                        return true;
                    if (wait.ArgumentList.Arguments.Any(a => Mentions(a.Expression, symbol, model, ct))
                        || symbol.Is(model.GetSymbolInfo(access.Expression, ct).Symbol))
                    {
                        return true;
                    }

                    break;
                case MemberAccessExpressionSyntax { Name.Identifier.ValueText: "IsCompleted" or "IsCompletedSuccessfully" or "IsFaulted" or "IsCanceled" or "Status" } state
                    when symbol.Is(model.GetSymbolInfo(state.Expression, ct).Symbol):
                    return true;
            }
        }

        return false;
    }

    // await t;  await t.ConfigureAwait(false);  await Task.WhenAll(t, u);  - but not  await Process(t);
    private static bool IsInsideOtherCall(ExpressionSyntax awaited, ISymbol symbol, SemanticModel model, CancellationToken ct)
    {
        if (IsCombinator(awaited))
            return false;

        awaited = SyntaxQueries.Unwrap(awaited);
        if (awaited is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ConfigureAwait" or "WaitAsync" } access })
            awaited = access.Expression;
        return !IsCombinator(awaited) && !symbol.Is(model.GetSymbolInfo(awaited, ct).Symbol);
    }

    private static bool IsCombinator(ExpressionSyntax expression) =>
        expression.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>()
            .Any(i => i.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "WhenAll" });

    private static bool Mentions(SyntaxNode node, ISymbol symbol, SemanticModel model, CancellationToken ct) =>
        node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Any(i => i.Identifier.ValueText == symbol.Name && symbol.Is(model.GetSymbolInfo(i, ct).Symbol));

    private static bool IsContinuationParameter(ISymbol parameter, SemanticModel model, CancellationToken ct) =>
        !parameter.DeclaringSyntaxReferences.IsEmpty
        && parameter.DeclaringSyntaxReferences[0].GetSyntax(ct).FirstAncestorOrSelf<AnonymousFunctionExpressionSyntax>() is
            { Parent: ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ContinueWith" or "ContinueWhenAll" or "ContinueWhenAny" } } } };

    private static bool IsWhenAnyResult(ILocalSymbol local, SemanticModel model, CancellationToken ct) =>
        !local.DeclaringSyntaxReferences.IsEmpty
        && local.DeclaringSyntaxReferences[0].GetSyntax(ct) is VariableDeclaratorSyntax { Initializer.Value: AwaitExpressionSyntax { Expression: { } awaited } }
        && awaited.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>()
            .Any(i => model.GetSymbolInfo(i, ct).Symbol is IMethodSymbol { Name: "WhenAny" });
}
