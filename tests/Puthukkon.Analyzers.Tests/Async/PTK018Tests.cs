using System.Threading.Tasks;
using Puthukkon.Analyzers.Async;

namespace Puthukkon.Analyzers.Tests.Async;

public class PTK018Tests : HintTests<PTK018_PollingLoopAnalyzer>
{
    protected override string Positive =>
        """
        using System.Threading;
        using System.Threading.Tasks;
        class C
        {
            async Task M(CancellationToken stop)
            {
                {|PTK018:while|} (!stop.IsCancellationRequested) { M2(); await Task.Delay(5, stop); }
                {|PTK018:for|} (;;) { await Task.Delay(5); }
            }
            void M2() { }
        }
        """;

    [Fact]
    public Task Retries_and_bounded_loops() => Check(
        """
        using System.Threading.Tasks;
        class C
        {
            async Task M(bool b)
            {
                while (true) { if (b) return; await Task.Delay(5); }
            }
            async Task N(bool b)
            {
                while (b) { await Task.Delay(5); }
                while (true) { await Task.Yield(); }
            }
        }
        """);

    [Fact]
    public Task No_PeriodicTimer() => Check(
        """
        using System.Threading.Tasks;
        class C { async Task M() { while (true) { await Task.Delay(5); } } }
        """,
        new() { Target = Target.Net472 });
}
