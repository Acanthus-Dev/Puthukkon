using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core.Json;

/// <summary>
/// The PTK001 pattern: <c>GetAsync</c> → <c>EnsureSuccessStatusCode</c> → <c>ReadAsStringAsync</c> → deserialize, where
/// the first two steps are optional.
/// </summary>
public sealed class HttpJsonRead
{
    private HttpJsonRead(JsonCall json, ExpressionSyntax content, InvocationExpressionSyntax read)
    {
        Json = json;
        Content = content;
        Read = read;
    }

    /// <summary>The deserialize call.</summary>
    public JsonCall Json { get; }

    /// <summary>The <c>HttpContent</c> expression, e.g. <c>response.Content</c>.</summary>
    public ExpressionSyntax Content { get; }

    /// <summary>The <c>ReadAsStringAsync</c> call.</summary>
    public InvocationExpressionSyntax Read { get; }

    /// <summary>The <c>client.GetAsync(url)</c> call when the whole chain can become <c>GetFromJsonAsync</c>, else null.</summary>
    public InvocationExpressionSyntax? Get { get; private set; }

    /// <summary>Statements the rewrite makes unnecessary, in source order.</summary>
    public IReadOnlyList<StatementSyntax> Removed { get; private set; } = [];

    /// <summary>The argument of <c>ConfigureAwait</c> on the awaited call that is replaced, or null.</summary>
    public ExpressionSyntax? ConfigureAwait { get; private set; }

    /// <summary>Matches the pattern around a deserialize call, or returns null.</summary>
    public static HttpJsonRead? TryMatch(JsonCall json, SemanticModel model, CancellationToken ct)
    {
        if (json.IsSerialize)
            return null;

        var input = SyntaxQueries.Unwrap(json.Input);
        if (TryGetRead(input, model, ct) is { } inline)
        {
            var match = new HttpJsonRead(json, inline.Content, inline.Read) { ConfigureAwait = inline.ConfigureAwait };
            if (OwningStatement(json.Syntax) is { } owner)
                match.TryExtendToGet(owner, null, model, ct);
            return match;
        }

        if (input is not IdentifierNameSyntax || OwningStatement(json.Syntax) is not { } statement)
            return null;

        // var json = await response.Content.ReadAsStringAsync();   [response.EnsureSuccessStatusCode();]   Deserialize(json)
        var previous = SyntaxQueries.Previous(statement);
        ExpressionStatementSyntax? ensureBetween = null;
        if (previous is ExpressionStatementSyntax ensure && EnsuredResponse(ensure, model, ct) is not null)
        {
            ensureBetween = ensure;
            previous = SyntaxQueries.Previous(ensure);
        }

        if (previous is null || SingleUseLocal(input, previous, model, ct) is not { } value || TryGetRead(value, model, ct) is not { } read)
            return null;
        if (ensureBetween is not null && SyntaxQueries.Unwrap(read.Content) is not MemberAccessExpressionSyntax)
            return null;

        var result = new HttpJsonRead(json, read.Content, read.Read) { ConfigureAwait = read.ConfigureAwait, Removed = [previous] };
        result.TryExtendToGet(previous, ensureBetween, model, ct);
        return result;
    }

    /// <summary>
    /// If <paramref name="expression"/> is a local declared by <paramref name="declaration"/> and used nowhere else,
    /// returns its initializer.
    /// </summary>
    internal static ExpressionSyntax? SingleUseLocal(ExpressionSyntax expression, StatementSyntax declaration, SemanticModel model, CancellationToken ct)
    {
        if (declaration is not LocalDeclarationStatementSyntax { Declaration.Variables: { Count: 1 } variables } || SyntaxQueries.HasDirectives(declaration)
            || variables[0].Initializer?.Value is not { } value
            || model.GetDeclaredSymbol(variables[0], ct) is not { } local
            || !local.Is(model.GetSymbolInfo(expression, ct).Symbol)
            || SyntaxQueries.CountReferences(SyntaxQueries.MemberScope(declaration), local, model, ct) != 1)
        {
            return null;
        }

        return SyntaxQueries.Unwrap(value);
    }

    /// <summary>The statement whose value the call directly provides (declaration, assignment, return), or null.</summary>
    internal static StatementSyntax? OwningStatement(ExpressionSyntax call)
    {
        SyntaxNode node = call;
        while (node.Parent is ParenthesizedExpressionSyntax or PostfixUnaryExpressionSyntax or CastExpressionSyntax
            || node.Parent is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.CoalesceExpression) && b.Left == node)
        {
            node = node.Parent;
        }

        return node.Parent switch
        {
            ReturnStatementSyntax r => r,
            AssignmentExpressionSyntax { Parent: ExpressionStatementSyntax s } a when a.Right == node && ThrowGuard.IsSimpleValue(a.Left) => s,
            EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Variables.Count: 1, Parent: LocalDeclarationStatementSyntax s } } } => s,
            _ => null,
        };
    }

    private static (ExpressionSyntax Content, InvocationExpressionSyntax Read, ExpressionSyntax? ConfigureAwait)? TryGetRead(
        ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        if (Awaited(expression) is not { } awaited
            || awaited.Call.Expression is not MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ReadAsStringAsync" } access
            || model.GetSymbolInfo(awaited.Call, ct).Symbol is not IMethodSymbol method
            || !method.ContainingType.IsNamed("System.Net.Http", "HttpContent"))
        {
            return null;
        }

        return (access.Expression, awaited.Call, awaited.ConfigureAwait);
    }

    // await call;   await call.ConfigureAwait(x);
    private static (InvocationExpressionSyntax Call, ExpressionSyntax? ConfigureAwait)? Awaited(ExpressionSyntax expression)
    {
        if (SyntaxQueries.Unwrap(expression) is not AwaitExpressionSyntax { Expression: InvocationExpressionSyntax call })
            return null;
        if (call is { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ConfigureAwait", Expression: InvocationExpressionSyntax inner }, ArgumentList.Arguments: { Count: 1 } args })
            return (inner, args[0].Expression);
        return (call, null);
    }

    private static ExpressionSyntax? EnsuredResponse(ExpressionStatementSyntax statement, SemanticModel model, CancellationToken ct) =>
        statement.Expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "EnsureSuccessStatusCode", Expression: IdentifierNameSyntax response } }
            && model.GetTypeInfo(response, ct).Type.IsNamed("System.Net.Http", "HttpResponseMessage")
            ? response
            : null;

    private void TryExtendToGet(StatementSyntax firstRemaining, ExpressionStatementSyntax? ensureAfterRead, SemanticModel model, CancellationToken ct)
    {
        // Without a success check GetFromJsonAsync would throw where the old code did not.
        if (Content is not MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Content", Expression: IdentifierNameSyntax responseUse })
        {
            return;
        }

        var ensure = ensureAfterRead ?? SyntaxQueries.Previous(firstRemaining) as ExpressionStatementSyntax;
        if (ensure is null || EnsuredResponse(ensure, model, ct) is not IdentifierNameSyntax ensured || SyntaxQueries.HasDirectives(ensure))
            return;

        var declaration = SyntaxQueries.Previous(ensureAfterRead is null ? ensure : firstRemaining);
        if (declaration is not LocalDeclarationStatementSyntax { Declaration.Variables: { Count: 1 } variables } || SyntaxQueries.HasDirectives(declaration)
            || variables[0].Initializer?.Value is not { } value
            || model.GetDeclaredSymbol(variables[0], ct) is not { } response
            || !response.Is(model.GetSymbolInfo(responseUse, ct).Symbol) || !response.Is(model.GetSymbolInfo(ensured, ct).Symbol)
            || SyntaxQueries.CountReferences(SyntaxQueries.MemberScope(declaration), response, model, ct) != 2
            || Awaited(value) is not { } awaited
            || model.GetSymbolInfo(awaited.Call, ct).Symbol is not IMethodSymbol { Name: "GetAsync" } get
            || !get.ContainingType.IsNamed("System.Net.Http", "HttpClient")
            || awaited.Call.Expression is not MemberAccessExpressionSyntax
            || get.Parameters.Any(p => p.Type.Name == "HttpCompletionOption")
            // A token that only guards the read would be lost.
            || Read.ArgumentList.Arguments.Count > 0 && awaited.Call.ArgumentList.Arguments.Count < 2)
        {
            return;
        }

        Get = awaited.Call;
        ConfigureAwait = awaited.ConfigureAwait ?? ConfigureAwait;
        Removed = ((IEnumerable<StatementSyntax>)[declaration, ensure, .. Removed]).OrderBy(s => s.SpanStart).ToList();
    }
}
