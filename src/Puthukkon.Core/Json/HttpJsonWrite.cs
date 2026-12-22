using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core.Json;

/// <summary>The PTK002 pattern: serialize → <c>StringContent</c> → <c>PostAsync</c> / <c>PutAsync</c> / <c>PatchAsync</c>.</summary>
public sealed record HttpJsonWrite(InvocationExpressionSyntax Send, JsonCall Json, string Replacement, IReadOnlyList<StatementSyntax> Removed)
{
    /// <summary>Matches the pattern around a send call, or returns null.</summary>
    public static HttpJsonWrite? TryMatch(InvocationExpressionSyntax send, SemanticModel model, CancellationToken ct)
    {
        if (send.Expression is not MemberAccessExpressionSyntax { Name.Identifier.ValueText: "PostAsync" or "PutAsync" or "PatchAsync" }
            || send.ArgumentList.Arguments.Count is not (2 or 3)
            || send.ArgumentList.Arguments.Any(a => a.NameColon is not null)
            || model.GetSymbolInfo(send, ct).Symbol is not IMethodSymbol method
            || !method.ContainingType.IsNamed("System.Net.Http", "HttpClient")
            || SyntaxQueries.HasDirectives(send))
        {
            return null;
        }

        var removed = new List<StatementSyntax>();
        var cursor = send.FirstAncestorOrSelf<StatementSyntax>();
        if (cursor is not (LocalDeclarationStatementSyntax or ExpressionStatementSyntax or ReturnStatementSyntax)
            || AsyncContext.EnclosingFunction(send) != AsyncContext.EnclosingFunction(cursor))
        {
            cursor = null; // Only the inline form can be matched safely here.
        }

        var content = Resolve(send.ArgumentList.Arguments[1].Expression);
        if (content is not BaseObjectCreationExpressionSyntax { Initializer: null, ArgumentList.Arguments: { Count: 3 } arguments }
            || !model.GetTypeInfo(content, ct).Type.IsNamed("System.Net.Http", "StringContent")
            || model.GetSymbolInfo(arguments[1].Expression, ct).Symbol is not IPropertySymbol { Name: "UTF8", ContainingType.Name: "Encoding" }
            || model.GetConstantValue(arguments[2].Expression, ct) is not { HasValue: true, Value: "application/json" })
        {
            return null;
        }

        if (Resolve(arguments[0].Expression) is not InvocationExpressionSyntax serialize
            || JsonCall.TryMatch(serialize, model, ct) is not { IsSerialize: true } json)
        {
            return null;
        }

        removed.Reverse();
        return new HttpJsonWrite(send, json, method.Name.Replace("Async", "AsJsonAsync"), removed);

        // Follows a single-use local to its declaration in the statement directly before.
        ExpressionSyntax? Resolve(ExpressionSyntax expression)
        {
            expression = SyntaxQueries.Unwrap(expression);
            if (expression is not IdentifierNameSyntax)
                return expression;
            if (cursor is null || SyntaxQueries.Previous(cursor) is not { } previous
                || HttpJsonRead.SingleUseLocal(expression, previous, model, ct) is not { } value)
            {
                return null;
            }

            removed.Add(previous);
            cursor = previous;
            return value;
        }
    }
}
