using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core;

/// <summary>Answers whether an <c>await</c> can legally be written at a given place.</summary>
public static class AsyncContext
{
    /// <summary>The nearest method, accessor, local function or lambda around <paramref name="node"/>.</summary>
    public static SyntaxNode? EnclosingFunction(SyntaxNode node)
    {
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            if (current is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax
                or AccessorDeclarationSyntax or BasePropertyDeclarationSyntax or BaseFieldDeclarationSyntax or GlobalStatementSyntax)
            {
                return current;
            }
        }

        return null;
    }

    /// <summary>True when <paramref name="node"/> sits directly in an <c>async</c> function (or in top-level statements).</summary>
    public static bool IsInAsyncFunction(SyntaxNode node) => EnclosingFunction(node) switch
    {
        MethodDeclarationSyntax m => m.Modifiers.Any(SyntaxKind.AsyncKeyword),
        LocalFunctionStatementSyntax l => l.Modifiers.Any(SyntaxKind.AsyncKeyword),
        AnonymousFunctionExpressionSyntax a => a.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword),
        GlobalStatementSyntax => true,
        _ => false,
    };

    /// <summary>
    /// True when no construct between <paramref name="node"/> and its function forbids <c>await</c>
    /// (lock, unsafe, fixed, query clauses, catch filters).
    /// </summary>
    public static bool AllowsAwait(SyntaxNode node)
    {
        var function = EnclosingFunction(node);
        for (var current = node; current is not null && current != function; current = current.Parent)
        {
            switch (current.Parent)
            {
                case LockStatementSyntax l when l.Statement == current:
                case UnsafeStatementSyntax:
                case FixedStatementSyntax:
                case CatchFilterClauseSyntax:
                case QueryExpressionSyntax:
                case QueryBodySyntax:
                case QueryClauseSyntax:
                case SelectOrGroupClauseSyntax:
                    return false;
            }
        }

        return true;
    }

    /// <summary>True when <c>await</c> can be inserted at <paramref name="node"/> without touching any signature.</summary>
    public static bool CanAwaitAt(SyntaxNode node) => IsInAsyncFunction(node) && AllowsAwait(node);

    /// <summary>Name of the single <c>CancellationToken</c> parameter of the enclosing function, if there is exactly one.</summary>
    public static string? CancellationTokenInScope(SyntaxNode node, SemanticModel model, System.Threading.CancellationToken ct)
    {
        var parameters = EnclosingFunction(node) switch
        {
            MethodDeclarationSyntax m => m.ParameterList.Parameters,
            LocalFunctionStatementSyntax l => l.ParameterList.Parameters,
            ParenthesizedLambdaExpressionSyntax p => p.ParameterList.Parameters,
            _ => default,
        };

        string? found = null;
        foreach (var parameter in parameters)
        {
            if (model.GetDeclaredSymbol(parameter, ct) is IParameterSymbol { RefKind: RefKind.None or RefKind.In } symbol
                && symbol.Type.IsNamed("System.Threading", "CancellationToken"))
            {
                if (found is not null)
                    return null;
                found = parameter.Identifier.Text;
            }
        }

        return found;
    }
}
