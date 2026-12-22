using System;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Mvvm;

/// <summary>PTK044: Click handler that calls the view model → command binding.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK044_ClickHandlerAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK044)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Windows.FrameworkElement") is not { } element || capabilities.GetType("System.Windows.RoutedEventArgs") is not { } args)
            return;

        context.RegisterSyntaxNodeAction(
            c =>
            {
                var method = (MethodDeclarationSyntax)c.Node;
                if (method.ParameterList.Parameters.Count != 2 || SingleExpression(method) is not { } expression
                    || c.SemanticModel.GetDeclaredSymbol(method, c.CancellationToken) is not { } symbol
                    || !symbol.Parameters[1].Type.IsOrInherits(args) || !symbol.ContainingType.IsOrInherits(element))
                {
                    return;
                }

                if (expression is AwaitExpressionSyntax awaited)
                    expression = awaited.Expression;
                if (expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access }
                    && c.SemanticModel.GetTypeInfo(access.Expression, c.CancellationToken).Type?.Name.EndsWith("ViewModel", StringComparison.Ordinal) == true)
                {
                    c.ReportDiagnostic(Finding(method.Identifier.GetLocation(), null, [symbol.Name]));
                }
            },
            SyntaxKind.MethodDeclaration);
    }

    private static ExpressionSyntax? SingleExpression(MethodDeclarationSyntax method) =>
        method.ExpressionBody?.Expression ?? (method.Body?.Statements is { Count: 1 } statements && statements[0] is ExpressionStatementSyntax statement ? statement.Expression : null);
}
