using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Concurrency;

/// <summary>PTK086: Lock around async work → SemaphoreSlim.WaitAsync.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK086_LockAroundAsyncAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK086)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var monitor = capabilities.GetType("System.Threading.Monitor");
        context.RegisterOperationAction(
            c =>
            {
                if (c.Operation.Syntax is LockStatementSyntax syntax && ((ILockOperation)c.Operation).Body.Descendants().Any(o => IsBlockingWait(o) && !o.IsInLambda()))
                    c.ReportDiagnostic(Finding(syntax.LockKeyword.GetLocation(), null, []));
            },
            OperationKind.Lock);

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name is "Enter" or "TryEnter" && call.TargetMethod.ContainingType.Is(monitor) && AsyncContext.IsInAsyncFunction(call.Syntax))
                    c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), null, []));
            },
            OperationKind.Invocation);
    }

    private static bool IsBlockingWait(IOperation operation) => operation switch
    {
        IPropertyReferenceOperation { Property.Name: "Result" } property => property.Property.ContainingType.IsTaskLike(),
        IInvocationOperation { TargetMethod.Name: "Wait" } call => call.TargetMethod.ContainingType.IsTaskLike(),
        IInvocationOperation { TargetMethod.Name: "GetResult" } call => call.Instance is IInvocationOperation { TargetMethod.Name: "GetAwaiter" } awaiter && awaiter.Instance?.Type.IsTaskLike() == true,
        _ => false,
    };
}
