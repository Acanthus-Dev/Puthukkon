using System.Threading.Tasks;
using Puthukkon.Analyzers.Caching;

namespace Puthukkon.Analyzers.Tests.Caching;

public class PTK145Tests : HintTests<PTK145_CheckThenSetAnalyzer>
{
    protected override string Positive =>
        """
        using Microsoft.Extensions.Caching.Memory;
        class C
        {
            int M(IMemoryCache c, string key)
            {
                if (!{|PTK145:c.TryGetValue(key, out int n)|}) { n = 5; c.Set(key, n); }
                return n;
            }
            int Locked(IMemoryCache c, string key) { lock (this) { if (!c.TryGetValue(key, out int n)) c.Set(key, n = 5); return n; } }
            int OtherKey(IMemoryCache c, string key) { if (!c.TryGetValue(key, out int n)) c.Set("b", n = 5); return n; }
        }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Caching);
}
