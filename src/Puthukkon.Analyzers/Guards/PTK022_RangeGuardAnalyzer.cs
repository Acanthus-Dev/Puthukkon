using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Guards;

/// <summary>PTK022: manual range guard → <c>ArgumentOutOfRangeException.ThrowIfXxx</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK022_RangeGuardAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK022)
{
    private const string ExceptionName = "System.ArgumentOutOfRangeException";

    private static readonly string[] HelperNames =
    [
        "ThrowIfNegative", "ThrowIfNegativeOrZero", "ThrowIfZero", "ThrowIfLessThan", "ThrowIfLessThanOrEqual",
        "ThrowIfGreaterThan", "ThrowIfGreaterThanOrEqual", "ThrowIfEqual", "ThrowIfNotEqual",
    ];

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var available = new HashSet<string>(HelperNames.Where(h => capabilities.HasMember(ExceptionName, h)));
        if (available.Count == 0)
            return;

        var exceptionType = capabilities.GetType(ExceptionName)!;
        context.RegisterSyntaxNodeAction(c => Analyze(c, exceptionType, available), SyntaxKind.IfStatement);
    }

    private void Analyze(SyntaxNodeAnalysisContext context, INamedTypeSymbol exceptionType, HashSet<string> available)
    {
        var (model, ct) = (context.SemanticModel, context.CancellationToken);
        var guard = ThrowGuard.TryMatch((IfStatementSyntax)context.Node, exceptionType, model, ct);
        if (guard?.Condition is not BinaryExpressionSyntax comparison
            || ThrowGuard.Argument(guard.Exception, "paramName") is not { } nameArgument
            || SyntaxQueries.NameArgument(nameArgument) is not { } name)
        {
            return;
        }

        var left = SyntaxQueries.Unwrap(comparison.Left);
        var right = SyntaxQueries.Unwrap(comparison.Right);
        var kind = comparison.Kind();
        if (left.ToString() != name)
        {
            if (right.ToString() != name)
                return;
            (left, right) = (right, left);
            kind = Mirror(kind);
        }

        var type = model.GetTypeInfo(left, ct).Type;
        if (type is null || !IsSupported(type))
            return;

        var other = model.GetConstantValue(right, ct);
        var isZero = other is { HasValue: true, Value: { } constant } && Convert.ToString(constant, System.Globalization.CultureInfo.InvariantCulture) == "0";
        var helper = Helper(kind, isZero, out var needsOther);
        if (helper is null || !available.Contains(helper))
            return;
        if (needsOther && !HasCommonType(type, right, other.HasValue, model, context))
            return;

        var arguments = ThrowGuard.HelperArguments(left, guard.Exception, needsOther ? right.WithoutTrivia().ToString() : null);
        if (arguments is null)
            return;

        var losesMessage = ThrowGuard.Argument(guard.Exception, "message") is not null;
        var canFix = !losesMessage || PuthukkonOptions.For(context.Options, context.Node.SyntaxTree).IsAggressive;
        context.ReportDiagnostic(Finding(
            guard.Location,
            canFix ? "Statement" : null,
            [helper, name, canFix ? Suffix.None : Suffix.CustomMessage],
            properties: [(DiagnosticProperties.Name, helper), (DiagnosticProperties.Extra, arguments)]));
    }

    private static string? Helper(SyntaxKind kind, bool isZero, out bool needsOther)
    {
        needsOther = !isZero;
        switch (kind)
        {
            case SyntaxKind.LessThanExpression:
                return isZero ? "ThrowIfNegative" : "ThrowIfLessThan";
            case SyntaxKind.LessThanOrEqualExpression:
                return isZero ? "ThrowIfNegativeOrZero" : "ThrowIfLessThanOrEqual";
            case SyntaxKind.EqualsExpression:
                return isZero ? "ThrowIfZero" : "ThrowIfEqual";
        }

        needsOther = true;
        return kind switch
        {
            SyntaxKind.GreaterThanExpression => "ThrowIfGreaterThan",
            SyntaxKind.GreaterThanOrEqualExpression => "ThrowIfGreaterThanOrEqual",
            SyntaxKind.NotEqualsExpression => "ThrowIfNotEqual",
            _ => null,
        };
    }

    private static SyntaxKind Mirror(SyntaxKind kind) => kind switch
    {
        SyntaxKind.LessThanExpression => SyntaxKind.GreaterThanExpression,
        SyntaxKind.LessThanOrEqualExpression => SyntaxKind.GreaterThanOrEqualExpression,
        SyntaxKind.GreaterThanExpression => SyntaxKind.LessThanExpression,
        SyntaxKind.GreaterThanOrEqualExpression => SyntaxKind.LessThanOrEqualExpression,
        _ => kind,
    };

    // Types whose operators and CompareTo/Equals agree for every value. Floating point (NaN, -0) does not qualify.
    private static bool IsSupported(ITypeSymbol type) =>
        type.SpecialType is SpecialType.System_Byte or SpecialType.System_SByte or SpecialType.System_Int16 or SpecialType.System_UInt16
            or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64
            or SpecialType.System_DateTime
        || type.IsNamed("System", "TimeSpan") || type.IsNamed("System", "DateTimeOffset") || type.IsNamed("System", "DateOnly");

    private static bool HasCommonType(ITypeSymbol type, ExpressionSyntax other, bool isConstant, SemanticModel model, SyntaxNodeAnalysisContext context)
    {
        var otherType = model.GetTypeInfo(other, context.CancellationToken).Type;
        if (type.Is(otherType))
            return true;

        // An int literal next to one of these types still infers a single T.
        return isConstant && otherType?.SpecialType == SpecialType.System_Int32
            && type.SpecialType is SpecialType.System_Int64 or SpecialType.System_Int16 or SpecialType.System_UInt16
                or SpecialType.System_Byte or SpecialType.System_SByte;
    }
}
