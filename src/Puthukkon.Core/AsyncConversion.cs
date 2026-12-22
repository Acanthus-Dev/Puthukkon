using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core;

/// <summary>Decides whether an <c>await</c> can be introduced, and whether a sync method can become async (PTK010).</summary>
public static class AsyncConversion
{
    /// <summary>
    /// True when replacing a blocking wait at <paramref name="node"/> with <c>await</c> compiles and keeps exception
    /// handling intact, provided the function around it is (or becomes) async.
    /// </summary>
    public static bool AwaitIsSafeAt(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        if (!AsyncContext.AllowsAwait(node))
            return false;

        var function = AsyncContext.EnclosingFunction(node);
        for (var current = node; current is not null && current != function; current = current.Parent)
        {
            // AggregateException would no longer be thrown.
            if (current.Parent is TryStatementSyntax t && t.Block == current
                && t.Catches.Any(c => c.Declaration is { } d && model.GetTypeInfo(d.Type, ct).Type.IsNamed("System", "AggregateException")))
            {
                return false;
            }
        }

        // Span locals cannot live across an await.
        return function is null || !function.DescendantNodes().OfType<VariableDeclaratorSyntax>()
            .Any(v => model.GetDeclaredSymbol(v, ct) is ILocalSymbol { Type.IsRefLikeType: true });
    }

    /// <summary>
    /// The calls to rewrite when <paramref name="method"/> becomes async, or null when it cannot: only private methods
    /// whose callers are all in the same declaration and can await qualify.
    /// </summary>
    public static IReadOnlyList<InvocationExpressionSyntax>? CallersToAwait(MethodDeclarationSyntax method, SemanticModel model, CancellationToken ct)
    {
        if (model.GetDeclaredSymbol(method, ct) is not { DeclaredAccessibility: Accessibility.Private } symbol
            || symbol.HasFixedSignature() || symbol.IsPartialDefinition || symbol.PartialDefinitionPart is not null
            || symbol.ContainingType.DeclaringSyntaxReferences.Length != 1
            || symbol.IsExtern || symbol.RefKind != RefKind.None || symbol.ReturnType.IsRefLikeType || symbol.ReturnType.IsTaskLike()
            || symbol.Parameters.Any(p => p.RefKind != RefKind.None || p.Type.IsRefLikeType)
            || symbol.Name == "Main" || symbol.GetAttributes().Length > 0
            || SyntaxQueries.ContainsYield(method)
            || method.Parent is not TypeDeclarationSyntax type)
        {
            return null;
        }

        // Nested types can call private members of the outer type, and the other way round.
        var outermost = type.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().Last();
        var callers = new List<InvocationExpressionSyntax>();
        foreach (var reference in SyntaxQueries.References(outermost, symbol, model, ct))
        {
            ExpressionSyntax expression = reference;
            if (reference.Parent is MemberAccessExpressionSyntax access && access.Name == reference)
                expression = access;
            if (expression.Parent is not InvocationExpressionSyntax call || call.Expression != expression
                || method.Span.Contains(call.Span)
                || !AsyncContext.CanAwaitAt(call) || !AwaitIsSafeAt(call, model, ct))
            {
                return null;
            }

            callers.Add(call);
        }

        // Generic calls are GenericName, not IdentifierName: be strict and give up on them.
        if (symbol.IsGenericMethod && outermost.DescendantNodes().OfType<GenericNameSyntax>().Any(g => g.Identifier.ValueText == symbol.Name))
            return null;

        // Without callers the method is dead or used by reflection: leave the signature alone.
        return callers.Count == 0 ? null : callers;
    }
}
