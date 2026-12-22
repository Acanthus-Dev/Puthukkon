using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Caching;

/// <summary>PTK143: ConnectionMultiplexer.Connect per call → shared multiplexer.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK143_MultiplexerPerCallAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK143)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("StackExchange.Redis.ConnectionMultiplexer") is not { } multiplexer)
            return;

        var services = capabilities.GetType("Microsoft.Extensions.DependencyInjection.IServiceCollection");
        var entryPoint = context.Compilation.GetEntryPoint(context.CancellationToken);
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name is not ("Connect" or "ConnectAsync") || !call.TargetMethod.ContainingType.Is(multiplexer)
                    || !Lifetime.IsPerCall(call, c.ContainingSymbol, entryPoint) || ((IMethodSymbol)c.ContainingSymbol).Parameters.Any(p => p.Type.Is(services)))
                {
                    return;
                }

                c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), null, [c.ContainingSymbol.Name]));
            },
            OperationKind.Invocation);
    }
}
