using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK152: ToList() before Where / Count / Any → query on IQueryable.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK152_EarlyToListAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK152)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (EntityFramework.TryCreate(capabilities) is null)
            return;

        var enumerable = capabilities.GetType("System.Linq.Enumerable");
        var queryable = capabilities.GetType("System.Linq.IQueryable`1");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name is not ("Where" or "Count" or "LongCount" or "Any" or "First" or "FirstOrDefault" or "Single" or "SingleOrDefault" or "Skip" or "Take")
                    || !call.TargetMethod.ContainingType.Is(enumerable) || call.Receiver()?.Unwrapped() is not IInvocationOperation { TargetMethod.Name: "ToList" or "ToArray" } load
                    || !load.TargetMethod.ContainingType.Is(enumerable) || load.Receiver()?.Unwrapped().Type.IsOrInherits(queryable) != true
                    || load.Syntax is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } syntax)
                {
                    return;
                }

                var canTranslate = call.Syntax is InvocationExpressionSyntax { ArgumentList.Arguments: var arguments } && arguments.All(a => IsSimple(a.Expression)) && RestIsSimple(call);
                var canFix = canTranslate && PuthukkonOptions.For(c.Options, syntax.SyntaxTree).IsAggressive;
                var suffix = canFix ? Suffix.None : canTranslate ? Suffix.BehaviourNote : Suffix.NoFix("the database might not support the condition");
                c.ReportDiagnostic(Finding(Location.Create(syntax.SyntaxTree, TextSpan.FromBounds(access.Name.SpanStart, syntax.Span.End)), canFix ? "Remove" : null,
                    [load.TargetMethod.Name + "()", call.TargetMethod.Name, suffix]));
            },
            OperationKind.Invocation);
    }

    // Everything after the removed call moves into the query too, up to the operator that runs it.
    private static bool RestIsSimple(IInvocationOperation call)
    {
        while (call.TargetMethod.Name is "Where" or "Skip" or "Take")
        {
            var consumer = call.Consumer();
            if (consumer is IForEachLoopOperation or IReturnOperation { ReturnedValue.Type.Name: "IEnumerable" })
                return true;
            if (consumer is not IArgumentOperation { Parent: IInvocationOperation { TargetMethod.IsExtensionMethod: true, Syntax: InvocationExpressionSyntax { ArgumentList.Arguments: var arguments } } next }
                || next.Receiver()?.Unwrapped() != call || !arguments.All(a => IsSimple(a.Expression)))
            {
                return false;
            }

            if (next.TargetMethod.Name is "ToList" or "ToArray")
                return true;
            call = next;
        }

        return call.TargetMethod.Name is "Count" or "LongCount" or "Any" or "First" or "FirstOrDefault" or "Single" or "SingleOrDefault";
    }

    private static bool IsSimple(ExpressionSyntax argument) => argument.DescendantNodesAndSelf().All(n => n switch
    {
        SimpleLambdaExpressionSyntax lambda => lambda.ExpressionBody is not null && lambda == argument,
        BinaryExpressionSyntax b => b.Kind() is SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression or SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression
            or SyntaxKind.LessThanExpression or SyntaxKind.LessThanOrEqualExpression or SyntaxKind.GreaterThanExpression or SyntaxKind.GreaterThanOrEqualExpression,
        PrefixUnaryExpressionSyntax or ParenthesizedExpressionSyntax or LiteralExpressionSyntax or IdentifierNameSyntax or ParameterSyntax => true,
        MemberAccessExpressionSyntax m => m.IsKind(SyntaxKind.SimpleMemberAccessExpression),
        _ => false,
    });
}
