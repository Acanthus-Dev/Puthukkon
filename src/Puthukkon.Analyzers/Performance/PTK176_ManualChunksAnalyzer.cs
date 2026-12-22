using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Performance;

/// <summary>PTK176: Skip/Take in a loop → Enumerable.Chunk.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK176_ManualChunksAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK176)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("System.Linq.Enumerable", "Chunk"))
            return;

        var enumerable = capabilities.GetType("System.Linq.Enumerable");
        context.RegisterOperationAction(
            c =>
            {
                var take = (IInvocationOperation)c.Operation;
                if (take.TargetMethod.Name != "Take" || !take.TargetMethod.ContainingType.Is(enumerable) || take.Receiver()?.Unwrapped() is not IInvocationOperation { TargetMethod.Name: "Skip" } skip
                    || skip.Arguments.ArgumentFor("count").ReferencedSymbol() is not { } position || take.Arguments.ArgumentFor("count") is not { } size
                    || take.Ancestors().OfType<IForLoopOperation>().FirstOrDefault() is not { } loop)
                {
                    return;
                }

                var advances = loop.AtLoopBottom.Select(b => (b as IExpressionStatementOperation)?.Operation).OfType<ICompoundAssignmentOperation>()
                    .Any(a => a.OperatorKind == BinaryOperatorKind.Add && position.Is(a.Target.ReferencedSymbol()) && a.Value.Syntax.ToString() == size.Syntax.ToString());
                if (advances)
                    c.ReportDiagnostic(Finding(take.Syntax.GetLocation(), null, [size.Syntax.ToString()]));
            },
            OperationKind.Invocation);
    }
}
