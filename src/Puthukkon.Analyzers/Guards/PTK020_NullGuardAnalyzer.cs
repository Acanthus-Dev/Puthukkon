using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Guards;

/// <summary>PTK020: manual null guard → <c>ArgumentNullException.ThrowIfNull</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK020_NullGuardAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK020)
{
    private const string Helper = "ThrowIfNull";

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("System.ArgumentNullException", Helper))
            return;

        var exceptionType = capabilities.GetType("System.ArgumentNullException")!;
        context.RegisterSyntaxNodeAction(c => AnalyzeIf(c, exceptionType), SyntaxKind.IfStatement);
        context.RegisterSyntaxNodeAction(c => AnalyzeCoalesce(c, exceptionType), SyntaxKind.CoalesceExpression);
    }

    private void AnalyzeIf(SyntaxNodeAnalysisContext context, INamedTypeSymbol exceptionType)
    {
        var guard = ThrowGuard.TryMatch((IfStatementSyntax)context.Node, exceptionType, context.SemanticModel, context.CancellationToken);
        if (guard is null || ThrowGuard.NullCheckedValue(guard.Condition, context.SemanticModel, context.CancellationToken) is not { } value)
            return;

        Report(context, guard.Location, "Statement", value, guard.Exception);
    }

    private void AnalyzeCoalesce(SyntaxNodeAnalysisContext context, INamedTypeSymbol exceptionType)
    {
        // y = x ?? throw new ArgumentNullException(nameof(x));   or   var y = x ?? throw ...;
        var coalesce = (BinaryExpressionSyntax)context.Node;
        if (coalesce.Right is not ThrowExpressionSyntax thrown || SyntaxQueries.HasDirectives(coalesce))
            return;
        if (!IsWholeValueOfStatement(coalesce, out var statement) || statement.Parent is not (BlockSyntax or SwitchSectionSyntax))
            return;
        if (ThrowGuard.TryGetException(thrown.Expression, exceptionType, context.SemanticModel, context.CancellationToken) is not { } exception)
            return;

        var value = SyntaxQueries.Unwrap(coalesce.Left);
        if (context.SemanticModel.GetTypeInfo(value, context.CancellationToken).Type is not { IsReferenceType: true })
            return;

        Report(context, coalesce.GetLocation(), "Coalesce", value, exception);
    }

    private void Report(SyntaxNodeAnalysisContext context, Location location, string variant, ExpressionSyntax value, IObjectCreationOperation exception)
    {
        if (ThrowGuard.HelperArguments(value, exception) is not { } arguments)
            return;

        var losesMessage = ThrowGuard.Argument(exception, "message") is not null;
        var canFix = !losesMessage || PuthukkonOptions.For(context.Options, context.Node.SyntaxTree).IsAggressive;
        context.ReportDiagnostic(Finding(
            location,
            canFix ? variant : null,
            [value.ToString(), canFix ? Suffix.None : Suffix.CustomMessage],
            properties: [(DiagnosticProperties.Name, Helper), (DiagnosticProperties.Extra, arguments)]));
    }

    private static bool IsWholeValueOfStatement(ExpressionSyntax expression, out StatementSyntax statement)
    {
        statement = null!;
        switch (expression.Parent)
        {
            case AssignmentExpressionSyntax { Parent: ExpressionStatementSyntax s } assignment
                when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && assignment.Right == expression && ThrowGuard.IsSimpleValue(assignment.Left):
                statement = s;
                return true;
            case EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Variables.Count: 1, Parent: LocalDeclarationStatementSyntax s } } }:
                statement = s;
                return true;
            default:
                return false;
        }
    }
}
