using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Async;

/// <summary>PTK019: Paged results collected in a list → IAsyncEnumerable&lt;T&gt;.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK019_BufferedPagesAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK019)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("System.Collections.Generic.IAsyncEnumerable`1") || capabilities.LanguageVersion < LanguageVersion.CSharp8)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod is not { Name: "AddRange", ContainingType.Name: "List" } || call.Instance is not ILocalReferenceOperation { Local: var list }
                    || !AsyncContext.IsInAsyncFunction(call.Syntax) || call.IsInLambda() || call.Ancestors().OfType<IWhileLoopOperation>().FirstOrDefault() is not { } loop
                    || !loop.Descendants().Any(o => o is IAwaitOperation)
                    || !loop.Outermost().Descendants().OfType<IReturnOperation>().Any(r => list.Is(r.ReturnedValue.ReferencedSymbol())))
                {
                    return;
                }

                c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), null, [list.Name]));
            },
            OperationKind.Invocation);
    }
}
