using System.Threading.Tasks;
using Puthukkon.Analyzers.Caching;

namespace Puthukkon.Analyzers.Tests.Caching;

public class PTK140Tests : HintTests<PTK140_RuntimeMemoryCacheAnalyzer>
{
    protected override string Positive =>
        """
        using System.Runtime.Caching;
        class C { object a = {|PTK140:MemoryCache.Default|}.Get("a"); object b = {|PTK140:new MemoryCache("x")|}; object M(MemoryCache c) => c.Get("a"); }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Caching);
}
