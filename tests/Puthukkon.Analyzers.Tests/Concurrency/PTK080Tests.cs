using System.Threading.Tasks;
using Puthukkon.Analyzers.Concurrency;

namespace Puthukkon.Analyzers.Tests.Concurrency;

public class PTK080Tests : HintTests<PTK080_LockedDictionaryCacheAnalyzer>
{
    protected override string Positive => """
        using System.Collections.Generic;
        class C
        {
            private readonly object _sync = new object();
            private readonly Dictionary<int, string> _cache = new Dictionary<int, string>();
            string Get(int id)
            {
                {|PTK080:lock|} (_sync)
                {
                    if (!_cache.TryGetValue(id, out var port))
                    {
                        port = id.ToString();
                        _cache[id] = port;
                    }
                    return port;
                }
            }
            void Put(int id) { {|PTK080:lock|} (_sync) { if (!_cache.ContainsKey(id)) _cache.Add(id, ""); } }
        }
        """;

    [Fact]
    public Task Works_on_net472() => Check(Positive, Target.Net472);

    [Fact]
    public Task Ignores_other_locks() => Check("""
        using System.Collections.Generic;
        class C
        {
            private readonly object _sync = new();
            private readonly Dictionary<int, int> _a = new(), _b = new();
            private readonly SortedDictionary<int, int> _s = new();
            void Read(int id) { lock (_sync) { _a.TryGetValue(id, out _); } }
            void Write(int id) { lock (_sync) { _a[id] = 1; } }
            void Two(int id) { lock (_sync) { if (_a.ContainsKey(id)) _b[id] = 1; } }
            void Sorted(int id) { lock (_sync) { if (!_s.ContainsKey(id)) _s[id] = 1; } }
            void NoLock(int id) { if (!_a.ContainsKey(id)) _a[id] = 1; }
        }
        """);
}
