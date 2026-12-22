using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core;

/// <summary>Syntax queries shared by the statement-pattern rules.</summary>
public static class SyntaxQueries
{
    /// <summary>Removes parentheses, casts to object and the null-forgiving operator around an expression.</summary>
    public static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax p:
                    expression = p.Expression;
                    break;
                case PostfixUnaryExpressionSyntax s when s.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    expression = s.Operand;
                    break;
                default:
                    return expression;
            }
        }
    }

    /// <summary>Returns the single statement of a block, or the statement itself; null when there are several.</summary>
    public static StatementSyntax? SingleStatement(StatementSyntax? statement) => statement switch
    {
        BlockSyntax { Statements.Count: 1 } b => SingleStatement(b.Statements[0]),
        BlockSyntax => null,
        _ => statement,
    };

    /// <summary>Statements of a block, or the statement itself as a one-item list.</summary>
    public static IReadOnlyList<StatementSyntax> Statements(StatementSyntax statement) =>
        statement is BlockSyntax block ? block.Statements : (IReadOnlyList<StatementSyntax>)[statement];

    /// <summary>The statement directly before <paramref name="statement"/> in the same block, or null.</summary>
    public static StatementSyntax? Previous(StatementSyntax statement)
    {
        var siblings = Siblings(statement);
        var index = siblings.IndexOf(statement);
        return index > 0 ? siblings[index - 1] : null;
    }

    /// <summary>Statements in the same block or switch section.</summary>
    public static SyntaxList<StatementSyntax> Siblings(StatementSyntax statement) => statement.Parent switch
    {
        BlockSyntax b => b.Statements,
        SwitchSectionSyntax s => s.Statements,
        _ => default,
    };

    /// <summary>True when the node contains #if / #region / #pragma directives, which a rewrite could lose.</summary>
    public static bool HasDirectives(SyntaxNode node) => node.ContainsDirectives;

    /// <summary>Counts references to <paramref name="symbol"/> inside <paramref name="scope"/>.</summary>
    public static int CountReferences(SyntaxNode scope, ISymbol symbol, SemanticModel model, CancellationToken ct) =>
        References(scope, symbol, model, ct).Count();

    /// <summary>All identifiers inside <paramref name="scope"/> that bind to <paramref name="symbol"/>.</summary>
    public static IEnumerable<IdentifierNameSyntax> References(SyntaxNode scope, ISymbol symbol, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in scope.DescendantNodes())
        {
            if (node is IdentifierNameSyntax id && id.Identifier.ValueText == symbol.Name
                && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(id, ct).Symbol?.OriginalDefinition, symbol.OriginalDefinition))
            {
                yield return id;
            }
        }
    }

    /// <summary>The outermost body that contains the node: used as the scope for local-variable references.</summary>
    public static SyntaxNode MemberScope(SyntaxNode node) =>
        node.FirstAncestorOrSelf<MemberDeclarationSyntax>(m => m is not GlobalStatementSyntax) is { } member and not BaseNamespaceDeclarationSyntax
            ? member
            : node.SyntaxTree.GetRoot();

    /// <summary>True for <c>nameof(name)</c> or the literal <c>"name"</c>.</summary>
    public static string? NameArgument(ExpressionSyntax expression) => Unwrap(expression) switch
    {
        LiteralExpressionSyntax l when l.IsKind(SyntaxKind.StringLiteralExpression) => l.Token.ValueText,
        InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" }, ArgumentList.Arguments: { Count: 1 } args } =>
            args[0].Expression switch
            {
                IdentifierNameSyntax id => id.Identifier.ValueText,
                MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
                _ => null,
            },
        _ => null,
    };

    /// <summary>
    /// Names that are used other than by calling them (method group, delegate, event subscription) anywhere in the
    /// compilation. Conservative: a coincidental name match only costs an unavailable fix, never a wrong one. The scan
    /// covers the whole project, so run it at most once per compilation and only when there is a finding.
    /// </summary>
    public static HashSet<string> NamesUsedWithoutCall(Compilation compilation, CancellationToken ct) =>
        NamesUsedWithoutCall(compilation.SyntaxTrees.Select(t => t.GetRoot(ct)), ct);

    /// <summary>Same, for a symbol that is only visible inside <paramref name="scopes"/>.</summary>
    public static HashSet<string> NamesUsedWithoutCall(IEnumerable<SyntaxNode> scopes, CancellationToken ct)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var scope in scopes)
        {
            ct.ThrowIfCancellationRequested();
            foreach (var node in scope.DescendantNodes())
            {
                if (node is not SimpleNameSyntax name || names.Contains(name.Identifier.ValueText))
                    continue;

                ExpressionSyntax expression = name;
                if (name.Parent is MemberAccessExpressionSyntax access && access.Name == name)
                    expression = access;
                else if (name.Parent is MemberBindingExpressionSyntax binding)
                    expression = binding;

                if (expression.Parent is InvocationExpressionSyntax invocation && invocation.Expression == expression)
                    continue;
                if (name.FirstAncestorOrSelf<InvocationExpressionSyntax>(i => i.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" }) is not null)
                    continue;

                names.Add(name.Identifier.ValueText);
            }
        }

        return names;
    }

    /// <summary>True when the function body contains a yield statement of its own.</summary>
    public static bool ContainsYield(SyntaxNode function) =>
        function.DescendantNodes(n => n == function || n is not (LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax))
            .Any(n => n is YieldStatementSyntax);
}
