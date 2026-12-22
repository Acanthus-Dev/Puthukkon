using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Concurrency;

public class PTK087Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.Collections.Concurrent;
        class C { object a = {|PTK087:new BlockingCollection<int>()|}; object b = new ConcurrentQueue<int>(); }
        """;
}
