using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Exceptions;

/// <summary>PTK303: Parse in try/catch → TryParse.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK303_ParseInTryAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK303)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var parseFailures = new[] { "System.FormatException", "System.OverflowException", "System.ArgumentException", "System.ArgumentNullException" }.Select(capabilities.GetType).ToList();
        var exception = capabilities.GetType("System.Exception");
        var system = capabilities.GetType("System.SystemException");

        context.RegisterSyntaxNodeAction(
            c =>
            {
                var statement = (TryStatementSyntax)c.Node;
                var (model, ct) = (c.SemanticModel, c.CancellationToken);
                if (statement.Finally is not null || statement.Block.Statements.Count != 1 || statement.Catches.Count == 0 || SyntaxQueries.HasDirectives(statement)
                    || ParsedValue(statement.Block.Statements[0]) is not InvocationExpressionSyntax { ArgumentList.Arguments: { Count: 1 } arguments } parse
                    || model.GetSymbolInfo(parse, ct).Symbol is not IMethodSymbol { Name: "Parse", IsStatic: true } method || !method.ReturnType.Is(method.ContainingType)
                    || !HasTryParse(method))
                {
                    return;
                }

                var types = statement.Catches.Select(k => k.Declaration is { } d ? model.GetTypeInfo(d.Type, ct).Type : exception).ToList();
                if (!types.All(t => t.Is(exception) || t.Is(system) || parseFailures.Any(p => t.Is(p))))
                    return;

                var catchesAll = types.Any(t => t.Is(exception) || t.Is(system)) && statement.Catches.Count == 1;
                var reason = !catchesAll ? "only some of the possible exceptions are caught"
                    : Shape(statement, model, ct) is null || !ThrowGuard.IsSimpleValue(arguments[0].Expression) ? "the code around it is more complex"
                    : null;
                c.ReportDiagnostic(Finding(
                    Location.Create(statement.SyntaxTree, statement.TryKeyword.Span), reason is null ? Shape(statement, model, ct) : null,
                    [method.ContainingType.ToMinimalDisplayString(model, statement.SpanStart), reason is null ? Suffix.None : Suffix.NoFix(reason)]));
            },
            SyntaxKind.TryStatement);
    }

    private static ExpressionSyntax? ParsedValue(StatementSyntax statement) => statement switch
    {
        ReturnStatementSyntax { Expression: { } value } => value,
        ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment } when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) => assignment.Right,
        _ => null,
    };

    private static bool HasTryParse(IMethodSymbol parse) => parse.ContainingType.GetMembers("TryParse").OfType<IMethodSymbol>().Any(m =>
        m.IsStatic && m.Parameters.Length == 2 && m.Parameters[0].Type.Is(parse.Parameters[0].Type) && m.Parameters[1].RefKind == RefKind.Out);

    private static string? Shape(TryStatementSyntax statement, SemanticModel model, CancellationToken ct)
    {
        var clause = statement.Catches[0];
        if (clause.Filter is not null || clause.Block.Statements.Count != 1 || clause.Block.DescendantTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia)))
            return null;

        switch (statement.Block.Statements[0], clause.Block.Statements[0])
        {
            case (ReturnStatementSyntax parsed, ReturnStatementSyntax { Expression: { } fallback }):
                var type = model.GetTypeInfo(parsed.Expression!, ct);
                return type.Type.Is(type.ConvertedType) && model.GetTypeInfo(fallback, ct) is var f && (f.Type.Is(type.Type) || model.GetConstantValue(fallback, ct).HasValue)
                    && Simple(fallback)
                    ? "Return"
                    : null;
            case (ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax parsed }, ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax fallback })
                when fallback.IsKind(SyntaxKind.SimpleAssignmentExpression):
                return model.GetSymbolInfo(parsed.Left, ct).Symbol is ILocalSymbol or IParameterSymbol or IFieldSymbol
                    && model.GetSymbolInfo(parsed.Left, ct).Symbol.Is(model.GetSymbolInfo(fallback.Left, ct).Symbol)
                    && model.GetTypeInfo(parsed.Left, ct).Type.Is(model.GetTypeInfo(parsed.Right, ct).Type) && Simple(fallback.Right)
                    ? "Assign"
                    : null;
            default:
                return null;
        }

        static bool Simple(ExpressionSyntax value) => value is LiteralExpressionSyntax or PrefixUnaryExpressionSyntax { Operand: LiteralExpressionSyntax } or DefaultExpressionSyntax || ThrowGuard.IsSimpleValue(value);
    }
}
