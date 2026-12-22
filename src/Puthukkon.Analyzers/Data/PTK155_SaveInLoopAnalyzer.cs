using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK155: SaveChanges() inside a loop → once after the loop.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK155_SaveInLoopAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK155)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (EntityFramework.TryCreate(capabilities) is not { } entityFramework)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name is not ("SaveChanges" or "SaveChangesAsync") || !entityFramework.IsContext(call.Instance?.Type) || !call.IsInLoop()
                    || call.Ancestors().TakeWhile(a => a is not ILoopOperation).Any(a => a is IConditionalOperation or ITryOperation))
                {
                    return;
                }

                c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), null, [call.TargetMethod.Name]));
            },
            OperationKind.Invocation);
    }
}
