using System.Threading.Tasks;
using Puthukkon.Analyzers.Concurrency;

namespace Puthukkon.Analyzers.Tests.Concurrency;

public class PTK087Tests : HintTests<PTK087_BlockingCollectionAnalyzer>
{
    protected override string Positive =>
        """
        using System.Collections.Concurrent;
        class C { object a = {|PTK087:new BlockingCollection<int>()|}; object b = new ConcurrentQueue<int>(); }
        """;
}
