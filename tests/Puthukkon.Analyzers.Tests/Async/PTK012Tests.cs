using System.Threading.Tasks;
using Puthukkon.Analyzers.Async;
using Puthukkon.CodeFixes.Async;

namespace Puthukkon.Analyzers.Tests.Async;

public class PTK012Tests : RuleTests<PTK012_ThreadSleepAnalyzer, PTK012_ThreadSleepCodeFix>
{
    protected override string Positive => """
        using System.Threading;
        using System.Threading.Tasks;
        class C { async Task M() { {|PTK012:Thread.Sleep(5)|}; await Task.Yield(); } }
        """;

    [Fact]
    public Task Fixes_and_trims_using() => Fix(
        """
        using System;
        using System.Threading;

        class C
        {
            async System.Threading.Tasks.Task M()
            {
                // wait
                {|PTK012:Thread.Sleep(500)|}; // half a second
                {|PTK012:Thread.Sleep(TimeSpan.FromSeconds(1))|};
            }
        }
        """,
        """
        using System;
        using System.Threading.Tasks;

        class C
        {
            async System.Threading.Tasks.Task M()
            {
                // wait
                await Task.Delay(500); // half a second
                await Task.Delay(TimeSpan.FromSeconds(1));
            }
        }
        """);

    [Fact]
    public Task Passes_the_token_in_scope() => Fix(
        """
        using System.Threading;
        using System.Threading.Tasks;
        class C
        {
            async Task M(CancellationToken stop) { {|PTK012:Thread.Sleep(5)|}; await Task.Yield(); }
            async Task N(CancellationToken a, CancellationToken b) { {|PTK012:Thread.Sleep(5)|}; await Task.Yield(); }
        }
        """,
        """
        using System.Threading;
        using System.Threading.Tasks;
        class C
        {
            async Task M(CancellationToken stop) { await Task.Delay(5, stop); await Task.Yield(); }
            async Task N(CancellationToken a, CancellationToken b) { await Task.Delay(5); await Task.Yield(); }
        }
        """);

    [Fact]
    public Task Lock_gets_a_hint_and_sync_code_is_ignored() => Check("""
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        static class Other { public static void Sleep(int ms) { } }
        class C
        {
            void Sync() => Thread.Sleep(1);
            async Task M()
            {
                await Task.Yield();
                lock (this) { {|PTK012:Thread.Sleep(5)|}; }
                Action a = () => Thread.Sleep(5);
                Other.Sleep(5);
            }
        }
        """);

    [Fact]
    public Task Works_on_net472() => Fix(
        "using System.Threading; using System.Threading.Tasks; class C { async Task M() { {|PTK012:Thread.Sleep(5)|}; await Task.Yield(); Thread.Yield(); } }",
        "using System.Threading; using System.Threading.Tasks; class C { async Task M() { await Task.Delay(5); await Task.Yield(); Thread.Yield(); } }",
        Target.Net472);
}
