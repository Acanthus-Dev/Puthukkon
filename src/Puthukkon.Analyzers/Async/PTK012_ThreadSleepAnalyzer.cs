using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Async;

/// <summary>PTK012: <c>Thread.Sleep</c> in an async function → <c>await Task.Delay</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK012_ThreadSleepAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK012)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var thread = capabilities.GetType("System.Threading.Thread");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name != "Sleep" || !call.TargetMethod.ContainingType.Is(thread)
                    || call.Syntax is not InvocationExpressionSyntax syntax || AsyncContext.EnclosingFunction(syntax) is GlobalStatementSyntax
                    || !AsyncContext.IsInAsyncFunction(syntax))
                {
                    return;
                }

                var canAwait = AsyncContext.AllowsAwait(syntax) && syntax.Parent is ExpressionStatementSyntax or AnonymousFunctionExpressionSyntax or ArrowExpressionClauseSyntax;
                var token = AsyncContext.CancellationTokenInScope(syntax, call.SemanticModel!, c.CancellationToken);
                c.ReportDiagnostic(Finding(syntax.GetLocation(), canAwait ? "Delay" : null, [], properties: [(DiagnosticProperties.Name, token)]));
            },
            OperationKind.Invocation);
    }
}
