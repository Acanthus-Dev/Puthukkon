using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers;

/// <summary>
/// Base class for rules that find blocking calls in async functions where the same type has an asynchronous version.
/// Message arguments: called method, asynchronous method, suffix.
/// </summary>
/// <param name="rule">The rule.</param>
/// <param name="types">Metadata names of the types whose methods block.</param>
/// <param name="ignored">Types that only work in memory.</param>
public abstract class AsyncCounterpartAnalyzer(DiagnosticDescriptor rule, string[] types, params string[] ignored) : PuthukkonAnalyzer(rule)
{
    /// <summary>Whether the method does I/O.</summary>
    protected virtual bool IsBlocking(IMethodSymbol method) => true;

    /// <inheritdoc />
    protected sealed override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var blocking = types.Select(capabilities.GetType).OfType<INamedTypeSymbol>().ToImmutableArray();
        var inMemory = ignored.Select(capabilities.GetType).OfType<INamedTypeSymbol>().ToImmutableArray();
        if (blocking.IsEmpty)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                var method = call.TargetMethod;
                if (method.IsExtensionMethod || !blocking.Any(t => (call.Instance?.Type ?? method.ContainingType).IsOrInherits(t)) || !IsBlocking(method)
                    || call.Syntax is not InvocationExpressionSyntax syntax || !AsyncContext.IsInAsyncFunction(syntax)
                    || AsyncContext.EnclosingFunction(syntax) is GlobalStatementSyntax)
                {
                    return;
                }

                var receiver = call.Instance?.Type;
                if (inMemory.Any(t => receiver.IsOrInherits(t)) || AsyncCounterpart.Find(method) is not { } counterpart)
                    return;

                var canFix = AsyncContext.AllowsAwait(syntax) && syntax.Expression is MemberAccessExpressionSyntax or SimpleNameSyntax;
                var token = counterpart.TakesToken && syntax.ArgumentList.Arguments.All(a => a.NameColon is null) && !method.Parameters.Any(p => p.IsParams)
                    && call.Arguments.All(a => a.ArgumentKind == ArgumentKind.Explicit)
                        ? AsyncContext.CancellationTokenInScope(syntax, call.SemanticModel!, c.CancellationToken)
                        : null;
                c.ReportDiagnostic(Finding(
                    syntax.GetLocation(),
                    canFix ? "Await" : null,
                    [method.Name, counterpart.Name, canFix ? Suffix.None : Suffix.NoFix("await is not possible here")],
                    properties: [(DiagnosticProperties.Name, counterpart.Name), (DiagnosticProperties.Extra, token)]));
            },
            OperationKind.Invocation);
    }
}
