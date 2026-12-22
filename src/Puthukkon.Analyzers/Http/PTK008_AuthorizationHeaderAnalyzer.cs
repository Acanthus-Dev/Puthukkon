using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Http;

/// <summary>PTK008: Authorization header as a string → AuthenticationHeaderValue.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK008_AuthorizationHeaderAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK008)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Net.Http.Headers.HttpRequestHeaders") is not { } headers)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name is not ("Add" or "TryAddWithoutValidation") || !(call.Instance?.Type).Is(headers) || call.Arguments.Length != 2
                    || call.Arguments[0].Value.ConstantValue is not { HasValue: true, Value: "Authorization" }
                    || call.Syntax is not InvocationExpressionSyntax { Parent: ExpressionStatementSyntax, Expression: MemberAccessExpressionSyntax } syntax
                    || Split(SyntaxQueries.Unwrap(syntax.ArgumentList.Arguments[1].Expression)) is not { } parts)
                {
                    return;
                }

                c.ReportDiagnostic(Finding(syntax.GetLocation(), "Header", [parts.Scheme], properties: [(DiagnosticProperties.Name, parts.Scheme), (DiagnosticProperties.Extra, parts.Value)]));
            },
            OperationKind.Invocation);
    }

    private static (string Scheme, string Value)? Split(ExpressionSyntax value)
    {
        switch (value)
        {
            case BinaryExpressionSyntax { Left: LiteralExpressionSyntax literal } add when add.IsKind(SyntaxKind.AddExpression):
                return Scheme(literal.Token.ValueText) is { } scheme ? (scheme, add.Right.WithoutTrivia().ToString()) : null;
            case InterpolatedStringExpressionSyntax { Contents: { Count: 2 } contents }
                when contents[0] is InterpolatedStringTextSyntax text && contents[1] is InterpolationSyntax { AlignmentClause: null, FormatClause: null } hole:
                return Scheme(text.TextToken.ValueText) is { } name ? (name, hole.Expression.WithoutTrivia().ToString()) : null;
            default:
                return null;
        }
    }

    private static string? Scheme(string text) => text is "Basic " or "Bearer " ? text.TrimEnd() : null;
}
