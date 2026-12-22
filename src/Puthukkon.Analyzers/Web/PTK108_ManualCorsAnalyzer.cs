using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK108: Manual CORS headers → CORS middleware.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK108_ManualCorsAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK108)
{
    private const string Header = "Access-Control-Allow-Origin";

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("Microsoft.AspNetCore.Http.HttpContext") && !capabilities.HasType("System.Web.HttpContext"))
            return;

        context.RegisterSyntaxNodeAction(
            c =>
            {
                var literal = (LiteralExpressionSyntax)c.Node;
                if (Header.Equals(literal.Token.ValueText, StringComparison.OrdinalIgnoreCase) && literal.Parent is ArgumentSyntax argument && !IsRead(argument))
                    c.ReportDiagnostic(Finding(literal.GetLocation(), null, [Header]));
            },
            SyntaxKind.StringLiteralExpression);
    }

    private static bool IsRead(ArgumentSyntax argument) => argument.Parent?.Parent switch
    {
        ElementAccessExpressionSyntax access => access.Parent is not AssignmentExpressionSyntax assignment || assignment.Left != access,
        InvocationExpressionSyntax call => call.ArgumentList.Arguments.Count < 2,
        _ => true,
    };
}
