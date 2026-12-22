using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Async;

/// <summary>PTK015: ContinueWith chains → await.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK015_ContinueWithAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK015)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var task = capabilities.GetType("System.Threading.Tasks.Task");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (IsContinueWith(call) && !call.Ancestors().TakeWhile(a => a is not IAnonymousFunctionOperation).OfType<IInvocationOperation>().Any(IsContinueWith)
                    && call.Syntax is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access })
                {
                    c.ReportDiagnostic(Finding(access.Name.GetLocation(), null, []));
                }
            },
            OperationKind.Invocation);

        bool IsContinueWith(IInvocationOperation call) => call.TargetMethod.Name == "ContinueWith" && call.TargetMethod.ContainingType.IsOrInherits(task);
    }
}
