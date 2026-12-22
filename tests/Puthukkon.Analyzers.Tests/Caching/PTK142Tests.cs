using System.Threading.Tasks;
using Puthukkon.Analyzers.Caching;

namespace Puthukkon.Analyzers.Tests.Caching;

public class PTK142Tests : HintTests<PTK142_TwoLevelCacheAnalyzer>
{
    protected override string Positive =>
        """
        using Microsoft.Extensions.Caching.Distributed;
        using Microsoft.Extensions.Caching.Memory;
        class {|PTK142:TwoLevel|} { private IMemoryCache _m; private IDistributedCache _d; }
        class OneLevel { private IMemoryCache _m; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Caching);
}
