using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Caching;

/// <summary>PTK145: Check-then-set cache code → GetOrCreateAsync / HybridCache.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK145_CheckThenSetAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK145)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var caches = new[] { "Microsoft.Extensions.Caching.Memory.IMemoryCache", "Microsoft.Extensions.Caching.Distributed.IDistributedCache" }
            .Select(capabilities.GetType).OfType<INamedTypeSymbol>().ToList();
        if (caches.Count == 0)
            return;

        context.RegisterOperationBlockAction(c =>
        {
            var calls = c.OperationBlocks.SelectMany(b => b.Descendants()).OfType<IInvocationOperation>().ToList();
            var cached = calls.Where(i => i.Receiver()?.Unwrapped().Type is { } type && caches.Any(k => type.Is(k))).ToList();
            var reads = cached.Where(i => i.TargetMethod.Name is "TryGetValue" or "Get" or "GetAsync" or "GetString" or "GetStringAsync").ToList();
            if (reads.Count == 0 || calls.Any(i => i.TargetMethod.Name is "Wait" or "WaitAsync" && i.TargetMethod.ContainingType.Name == "SemaphoreSlim")
                || c.OperationBlocks.Any(b => b.Descendants().OfType<ILockOperation>().Any()))
            {
                return;
            }

            foreach (var read in reads)
            {
                if (cached.Any(w => w.TargetMethod.Name is "Set" or "SetAsync" or "SetString" or "SetStringAsync" && w.Syntax.SpanStart > read.Syntax.SpanStart
                    && Key(w) is { } key && key == Key(read)))
                {
                    c.ReportDiagnostic(Finding(read.Syntax.GetLocation(), null, []));
                    return;
                }
            }
        });
    }

    private static string? Key(IInvocationOperation call) => call.Arguments.ArgumentFor("key")?.Syntax.ToString();
}
