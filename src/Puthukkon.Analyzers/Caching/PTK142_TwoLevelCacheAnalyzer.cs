using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Caching;

/// <summary>PTK142: Hand-made memory + Redis cache → HybridCache.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK142_TwoLevelCacheAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK142)
{
    private static readonly string[] Distributed =
    [
        "Microsoft.Extensions.Caching.Distributed.IDistributedCache", "StackExchange.Redis.IDatabase", "StackExchange.Redis.IConnectionMultiplexer",
    ];

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("Microsoft.Extensions.Caching.Memory.IMemoryCache") is not { } memory)
            return;

        var distributed = Distributed.Select(capabilities.GetType).ToList();
        var note = capabilities.HasType("Microsoft.Extensions.Caching.Hybrid.HybridCache") ? Suffix.None : Suffix.AddPackage("Microsoft.Extensions.Caching.Hybrid");
        context.RegisterSymbolAction(
            c =>
            {
                var type = (INamedTypeSymbol)c.Symbol;
                var fields = type.GetMembers().OfType<IFieldSymbol>().Select(f => f.Type).ToList();
                if (fields.Any(f => f.Is(memory)) && fields.Any(f => distributed.Any(d => f.Is(d))))
                    c.ReportDiagnostic(Finding(type.Locations[0], null, [type.Name, note]));
            },
            SymbolKind.NamedType);
    }
}
