using System.Threading.Tasks;
using Puthukkon.Analyzers.Async;

namespace Puthukkon.Analyzers.Tests.Async;

public class PTK019Tests : HintTests<PTK019_BufferedPagesAnalyzer>
{
    protected override string Positive =>
        """
        using System.Collections.Generic;
        using System.Threading.Tasks;
        class C
        {
            Task<List<int>> Page(int n) => Task.FromResult(new List<int>());
            async Task<List<int>> All()
            {
                var all = new List<int>(); var n = 0;
                while (n < 5) { var p = await Page(n++); {|PTK019:all.AddRange(p)|}; }
                return all;
            }
            async Task<int> Sum()
            {
                var all = new List<int>(); var n = 0;
                while (n < 5) { var p = await Page(n++); all.AddRange(p); }
                return all.Count;
            }
        }
        """;
}
