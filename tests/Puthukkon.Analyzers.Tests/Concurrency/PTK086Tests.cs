using System.Threading.Tasks;
using Puthukkon.Analyzers.Concurrency;

namespace Puthukkon.Analyzers.Tests.Concurrency;

public class PTK086Tests : HintTests<PTK086_LockAroundAsyncAnalyzer>
{
    protected override string Positive =>
        """
        using System.Threading.Tasks;
        class C { int _x; void M(Task<int> t) { {|PTK086:lock|} (this) { _x = t.Result; } } }
        """;

    [Fact]
    public Task Other_waits_and_locks() => Check(
        """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        class C
        {
            void M(Task<int> t)
            {
                {|PTK086:lock|} (this) { t.GetAwaiter().GetResult(); }
                {|PTK086:lock|} (this) { t.Wait(); }
                lock (this) { Func<int> later = () => t.Result; }
                Monitor.Enter(this);
            }
            async Task N(Task t) { {|PTK086:Monitor.Enter(this)|}; await t; }
        }
        """);
}
