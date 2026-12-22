using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Concurrency;

/// <summary>PTK082: new Thread / ThreadPool.QueueUserWorkItem → Task.Run.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK082_ThreadForShortWorkAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK082)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var thread = capabilities.GetType("System.Threading.Thread");
        var pool = capabilities.GetType("System.Threading.ThreadPool");

        context.RegisterOperationAction(
            c =>
            {
                var creation = (IObjectCreationOperation)c.Operation;
                if (creation.Type.Is(thread) && creation.Arguments.Length == 1 && !NeedsOwnThread(creation))
                    c.ReportDiagnostic(Finding(creation.Syntax.GetLocation(), null, ["new Thread", Suffix.None]));
            },
            OperationKind.ObjectCreation);

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name != "QueueUserWorkItem" || !call.TargetMethod.ContainingType.Is(pool))
                    return;

                var isSimple = call.Syntax is InvocationExpressionSyntax { Parent: ExpressionStatementSyntax, ArgumentList.Arguments: { Count: 1 } arguments }
                    && arguments[0].Expression is LambdaExpressionSyntax lambda && !UsesParameter(lambda, call.SemanticModel!, c.CancellationToken);
                var canFix = isSimple && PuthukkonOptions.For(c.Options, call.Syntax.SyntaxTree).IsAggressive;
                var suffix = canFix ? Suffix.None : isSimple ? Suffix.BehaviourNote : Suffix.NoFix("the callback uses its state");
                c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), canFix ? "Run" : null, ["ThreadPool.QueueUserWorkItem", suffix]));
            },
            OperationKind.Invocation);
    }

    private static bool NeedsOwnThread(IObjectCreationOperation creation)
    {
        var target = creation.Consumer() switch
        {
            IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declarator } => declarator.Symbol,
            ISimpleAssignmentOperation assignment => assignment.Target.ReferencedSymbol(),
            _ => null,
        };
        if (creation.Initializer?.Descendants().OfType<IPropertyReferenceOperation>().Any(p => p.Property.Name == "Priority") == true)
            return true;

        return target is not null && creation.Outermost().Descendants().Any(o => o switch
        {
            IInvocationOperation { TargetMethod.Name: "SetApartmentState" or "TrySetApartmentState" } call => target.Is(call.Instance.ReferencedSymbol()),
            IPropertyReferenceOperation { Property.Name: "Priority" } property => target.Is(property.Instance.ReferencedSymbol()),
            _ => false,
        });
    }

    private static bool UsesParameter(LambdaExpressionSyntax lambda, SemanticModel model, CancellationToken ct) =>
        model.GetSymbolInfo(lambda, ct).Symbol is not IMethodSymbol { Parameters: { Length: 1 } parameters }
        || SyntaxQueries.CountReferences(lambda.Body, parameters[0], model, ct) > 0;
}
