using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Async;

/// <summary>PTK014: Task.WaitAll / WaitAny in async methods → await Task.WhenAll / WhenAny.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK014_WaitAllAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK014)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var task = capabilities.GetType("System.Threading.Tasks.Task");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                var method = call.TargetMethod;
                if (method.Name is not ("WaitAll" or "WaitAny") || !method.ContainingType.Is(task) || call.Syntax is not InvocationExpressionSyntax syntax
                    || !AsyncContext.IsInAsyncFunction(syntax))
                {
                    return;
                }

                var reason = method.Parameters.Length != 1 ? "it has a timeout or cancellation token"
                    : syntax.Parent is not ExpressionStatementSyntax ? "its result is used"
                    : !AsyncConversion.AwaitIsSafeAt(syntax, call.SemanticModel!, c.CancellationToken) ? "await is not possible here"
                    : null;
                var replacement = method.Name == "WaitAll" ? "WhenAll" : "WhenAny";
                c.ReportDiagnostic(Finding(
                    syntax.GetLocation(), reason is null ? "Await" : null, [replacement, method.Name, reason is null ? Suffix.None : Suffix.NoFix(reason)],
                    properties: (DiagnosticProperties.Name, replacement)));
            },
            OperationKind.Invocation);
    }
}
