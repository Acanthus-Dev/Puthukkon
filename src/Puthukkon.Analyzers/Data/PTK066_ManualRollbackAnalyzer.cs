using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK066: Manual rollback in catch → using for transactions.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK066_ManualRollbackAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK066)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.IDisposable") is not { } disposable)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name is not ("BeginTransaction" or "BeginTransactionAsync"))
                    return;

                var value = call.Consumer() is IAwaitOperation awaited ? awaited.Consumer() : call.Consumer();
                var variable = value switch
                {
                    IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declarator } => declarator.Symbol,
                    ISimpleAssignmentOperation { Target: ILocalReferenceOperation local } => local.Local,
                    _ => null,
                };
                if (variable is null || !variable.Type.IsOrInherits(disposable) || variable.IsUsing || call.Ancestors().Any(a => a is IUsingOperation u && u.Resources.Syntax.Span.Contains(call.Syntax.Span)))
                    return;

                var isRolledBack = call.Outermost().Descendants().OfType<ICatchClauseOperation>().Any(k => k.Handler.Descendants().OfType<IInvocationOperation>()
                    .Any(r => r.TargetMethod.Name is "Rollback" or "RollbackAsync" && variable.Is((r.Instance is IConditionalAccessInstanceOperation ? Accessed(r) : r.Instance).ReferencedSymbol())));
                if (isRolledBack)
                    c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), null, [variable.Name]));
            },
            OperationKind.Invocation);
    }

    // tx?.Rollback()
    private static IOperation? Accessed(IOperation call) => call.Ancestors().OfType<IConditionalAccessOperation>().FirstOrDefault()?.Operation;
}
