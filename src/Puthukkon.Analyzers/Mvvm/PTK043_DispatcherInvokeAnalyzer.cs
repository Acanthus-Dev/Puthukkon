using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Mvvm;

/// <summary>PTK043: Dispatcher.Invoke(new Action(...)) → await Dispatcher.InvokeAsync(...).</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK043_DispatcherInvokeAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK043)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("System.Windows.Threading.Dispatcher", "InvokeAsync"))
            return;

        var dispatcher = capabilities.GetType("System.Windows.Threading.Dispatcher");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name != "Invoke" || !call.TargetMethod.ContainingType.Is(dispatcher) || call.Syntax is not InvocationExpressionSyntax syntax
                    || syntax.ArgumentList.Arguments.Count != 1 || !AsyncContext.IsInAsyncFunction(syntax))
                {
                    return;
                }

                var canFix = syntax.Expression is MemberAccessExpressionSyntax && AsyncContext.AllowsAwait(syntax) && call.Arguments[0].Value.Unwrapped() switch
                {
                    IDelegateCreationOperation { Target: IAnonymousFunctionOperation lambda } => !lambda.Symbol.IsAsync && lambda.Symbol.Parameters.IsEmpty,
                    IDelegateCreationOperation { Target: IMethodReferenceOperation method } => !method.Method.IsAsync && method.Method.Parameters.IsEmpty,
                    _ => false,
                };
                c.ReportDiagnostic(Finding(syntax.GetLocation(), canFix ? "Await" : null, [canFix ? Suffix.None : Suffix.NoFix("the delegate cannot be passed on")]));
            },
            OperationKind.Invocation);
    }
}
