using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Mvvm;

/// <summary>PTK045: Custom bool to Visibility converter → BooleanToVisibilityConverter.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK045_VisibilityConverterAnalyzer() : UsageAnalyzer(Descriptors.PTK045, Usage.Derive("System.Windows.Data.IValueConverter"))
{
    protected override bool AppliesTo(CompilationCapabilities capabilities) => capabilities.HasType("System.Windows.Controls.BooleanToVisibilityConverter");

    protected override bool Accepts(INamedTypeSymbol type, CompilationCapabilities capabilities) =>
        type.GetMembers("Convert").OfType<IMethodSymbol>().Any(m => m.DeclaringSyntaxReferences.Length == 1
            && m.DeclaringSyntaxReferences[0].GetSyntax() is MethodDeclarationSyntax method && Returned(method) is ConditionalExpressionSyntax choice
            && IsVisibility(choice.WhenTrue, "Visible") && IsVisibility(choice.WhenFalse, "Collapsed") && IsTheValue(choice.Condition, m.Parameters[0].Name));

    private static ExpressionSyntax? Returned(MethodDeclarationSyntax method)
    {
        var value = method.ExpressionBody?.Expression ?? (method.Body?.Statements is { Count: 1 } statements ? (statements[0] as ReturnStatementSyntax)?.Expression : null);
        return value is null ? null : SyntaxQueries.Unwrap(value);
    }

    private static bool IsVisibility(ExpressionSyntax expression, string name) =>
        expression is MemberAccessExpressionSyntax { Expression: var owner } access && access.Name.Identifier.ValueText == name && owner.ToString().EndsWith("Visibility", StringComparison.Ordinal);

    // (bool)value, value is true, value is bool b && b
    private static bool IsTheValue(ExpressionSyntax condition, string parameter) => SyntaxQueries.Unwrap(condition) switch
    {
        CastExpressionSyntax { Expression: IdentifierNameSyntax name } => name.Identifier.ValueText == parameter,
        IsPatternExpressionSyntax { Expression: IdentifierNameSyntax name, Pattern: ConstantPatternSyntax { Expression: LiteralExpressionSyntax literal } } =>
            name.Identifier.ValueText == parameter && literal.IsKind(SyntaxKind.TrueLiteralExpression),
        BinaryExpressionSyntax { Left: IsPatternExpressionSyntax { Expression: IdentifierNameSyntax name, Pattern: DeclarationPatternSyntax { Designation: SingleVariableDesignationSyntax local } }, Right: IdentifierNameSyntax right } and =>
            and.IsKind(SyntaxKind.LogicalAndExpression) && name.Identifier.ValueText == parameter && right.Identifier.ValueText == local.Identifier.ValueText,
        _ => false,
    };
}
