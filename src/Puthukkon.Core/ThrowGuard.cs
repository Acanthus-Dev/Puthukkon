using System;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Puthukkon.Core;

/// <summary>
/// A guard clause: <c>if (condition) throw new XxxException(...);</c> without an else, in a place where the whole
/// statement can be replaced by a call.
/// </summary>
public sealed class ThrowGuard
{
    private ThrowGuard(IfStatementSyntax statement, IObjectCreationOperation exception)
    {
        Statement = statement;
        Exception = exception;
    }

    public IfStatementSyntax Statement { get; }

    public ExpressionSyntax Condition => SyntaxQueries.Unwrap(Statement.Condition);

    public IObjectCreationOperation Exception { get; }

    /// <summary>From the <c>if</c> keyword to the closing parenthesis.</summary>
    public Location Location =>
        Location.Create(Statement.SyntaxTree, Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(Statement.IfKeyword.SpanStart, Statement.CloseParenToken.Span.End));

    /// <summary>Matches the guard shape, or returns null.</summary>
    public static ThrowGuard? TryMatch(IfStatementSyntax statement, INamedTypeSymbol exceptionType, SemanticModel model, CancellationToken ct)
    {
        if (statement.Else is not null || statement.Parent is ElseClauseSyntax || SyntaxQueries.HasDirectives(statement))
            return null;
        if (SyntaxQueries.SingleStatement(statement.Statement) is not ThrowStatementSyntax { Expression: { } thrown })
            return null;

        return TryGetException(thrown, exceptionType, model, ct) is { } creation ? new ThrowGuard(statement, creation) : null;
    }

    /// <summary>Returns the creation of exactly <paramref name="exceptionType"/> (without initializer), or null.</summary>
    public static IObjectCreationOperation? TryGetException(ExpressionSyntax thrown, INamedTypeSymbol exceptionType, SemanticModel model, CancellationToken ct)
    {
        if (SyntaxQueries.Unwrap(thrown) is not BaseObjectCreationExpressionSyntax { Initializer: null } syntax)
            return null;

        return model.GetOperation(syntax, ct) is IObjectCreationOperation creation && creation.Type.Is(exceptionType) ? creation : null;
    }

    /// <summary>The argument passed for the constructor parameter called <paramref name="parameter"/>, or null.</summary>
    public static ExpressionSyntax? Argument(IObjectCreationOperation creation, string parameter) =>
        creation.Arguments.FirstOrDefault(a => a.ArgumentKind == ArgumentKind.Explicit && a.Parameter?.Name == parameter)?.Value.Syntax as ExpressionSyntax;

    /// <summary>
    /// Text of the arguments for a throw helper: the checked expression, plus the parameter name when it differs from
    /// what <c>CallerArgumentExpression</c> would produce. Null when the exception names no parameter.
    /// </summary>
    public static string? HelperArguments(ExpressionSyntax value, IObjectCreationOperation exception, string? otherArgument = null)
    {
        if (!IsSimpleValue(value) || Argument(exception, "paramName") is not { } nameArgument)
            return null;
        if (SyntaxQueries.NameArgument(nameArgument) is not { } name)
            return null;

        var text = value.WithoutTrivia().ToString();
        var arguments = otherArgument is null ? text : text + ", " + otherArgument;
        return name == text ? arguments : arguments + ", " + nameArgument.WithoutTrivia();
    }

    /// <summary>Names and member access chains: cheap to repeat and free of side effects.</summary>
    public static bool IsSimpleValue(ExpressionSyntax expression) => expression switch
    {
        IdentifierNameSyntax or ThisExpressionSyntax => true,
        MemberAccessExpressionSyntax m when m.IsKind(SyntaxKind.SimpleMemberAccessExpression) => IsSimpleValue(m.Expression),
        _ => false,
    };

    /// <summary>
    /// Matches <c>x == null</c>, <c>null == x</c>, <c>x is null</c> and <c>ReferenceEquals(x, null)</c> for reference
    /// types without a custom equality operator, and returns <c>x</c>.
    /// </summary>
    public static ExpressionSyntax? NullCheckedValue(ExpressionSyntax condition, SemanticModel model, CancellationToken ct)
    {
        ExpressionSyntax? value = null;
        switch (condition)
        {
            case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.EqualsExpression):
                if (IsNull(b.Right))
                    value = b.Left;
                else if (IsNull(b.Left))
                    value = b.Right;
                if (value is null || HasCustomEquality(b, model, ct))
                    return null;
                break;
            case IsPatternExpressionSyntax { Pattern: ConstantPatternSyntax constant } p when IsNull(constant.Expression):
                value = p.Expression;
                break;
            case InvocationExpressionSyntax { ArgumentList.Arguments: { Count: 2 } args } invocation
                when model.GetSymbolInfo(invocation, ct).Symbol is IMethodSymbol { Name: "ReferenceEquals", ContainingType.SpecialType: SpecialType.System_Object }:
                value = IsNull(args[1].Expression) ? args[0].Expression : IsNull(args[0].Expression) ? args[1].Expression : null;
                break;
        }

        if (value is null)
            return null;

        value = SyntaxQueries.Unwrap(value);
        if (value is CastExpressionSyntax { Type: PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.ObjectKeyword } } cast)
            value = SyntaxQueries.Unwrap(cast.Expression);
        return model.GetTypeInfo(value, ct).Type is { IsReferenceType: true } ? value : null;
    }

    private static bool IsNull(ExpressionSyntax expression) => SyntaxQueries.Unwrap(expression).IsKind(SyntaxKind.NullLiteralExpression);

    private static bool HasCustomEquality(BinaryExpressionSyntax comparison, SemanticModel model, CancellationToken ct)
    {
        if (model.GetOperation(comparison, ct) is not IBinaryOperation { OperatorMethod: { } method })
            return false;

        // string, delegates and records compare null the way "is null" does.
        return !(method.ContainingType is { SpecialType: SpecialType.System_String or SpecialType.System_Delegate or SpecialType.System_MulticastDelegate }
            or { IsRecord: true });
    }
}
