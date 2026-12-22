using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Guards;

/// <summary>PTK024: Code Contracts → built-in throw helpers.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK024_CodeContractsAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK024)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Diagnostics.Contracts.Contract") is not { } contract)
            return;

        var hasHelper = capabilities.HasMember("System.ArgumentNullException", "ThrowIfNull");
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var call = (InvocationExpressionSyntax)c.Node;
                var name = (call.Expression as MemberAccessExpressionSyntax)?.Name.Identifier.ValueText ?? (call.Expression as SimpleNameSyntax)?.Identifier.ValueText;
                if (name is not ("Requires" or "Ensures" or "Invariant" or "EndContractBlock")
                    || c.SemanticModel.GetSymbolInfo(call, c.CancellationToken).Symbol is not IMethodSymbol method || !method.ContainingType.Is(contract))
                {
                    return;
                }

                var value = name == "Requires" && hasHelper && call.Parent is ExpressionStatementSyntax ? NotNullParameter(call.ArgumentList.Arguments[0].Expression, c.SemanticModel, c.CancellationToken) : null;
                var canFix = value is not null && PuthukkonOptions.For(c.Options, call.SyntaxTree).IsAggressive;
                c.ReportDiagnostic(Finding(
                    call.GetLocation(), canFix ? "ThrowIfNull" : null, [canFix || value is null ? Suffix.None : Suffix.BehaviourNote], properties: (DiagnosticProperties.Name, value)));
            },
            SyntaxKind.InvocationExpression);
    }

    private static string? NotNullParameter(ExpressionSyntax condition, SemanticModel model, CancellationToken ct) =>
        SyntaxQueries.Unwrap(condition) is BinaryExpressionSyntax { Left: IdentifierNameSyntax name, Right: LiteralExpressionSyntax right } check
        && check.IsKind(SyntaxKind.NotEqualsExpression) && right.IsKind(SyntaxKind.NullLiteralExpression)
        && model.GetSymbolInfo(name, ct).Symbol is IParameterSymbol { Type.IsReferenceType: true }
            ? name.Identifier.Text
            : null;
}
