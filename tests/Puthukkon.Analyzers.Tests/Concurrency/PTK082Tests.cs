using System.Threading.Tasks;
using Puthukkon.Analyzers.Concurrency;
using Puthukkon.CodeFixes.Concurrency;

namespace Puthukkon.Analyzers.Tests.Concurrency;

public class PTK082Tests : RuleTests<PTK082_ThreadForShortWorkAnalyzer, PTK082_ThreadForShortWorkCodeFix>
{
    protected override string Positive =>
        """
        using System.Threading;
        class C { void M() { {|PTK082:new Thread(M)|}.Start(); {|PTK082:ThreadPool.QueueUserWorkItem(_ => M())|}; } }
        """;

    [Fact]
    public Task Queues_a_task() => Fix(
        """
        using System.Threading;

        class C
        {
            void M(object x)
            {
                {|PTK082:ThreadPool.QueueUserWorkItem(_ => M(1))|}; // later
                {|PTK082:ThreadPool.QueueUserWorkItem(s => { M(2); })|};
                {|PTK082:ThreadPool.QueueUserWorkItem(s => M(s))|};
                {|PTK082:ThreadPool.QueueUserWorkItem(M)|};
            }
        }
        """,
        """
        using System.Threading;
        using System.Threading.Tasks;

        class C
        {
            void M(object x)
            {
                Task.Run(() => M(1)); // later
                Task.Run(() => { M(2); });
                {|PTK082:ThreadPool.QueueUserWorkItem(s => M(s))|};
                {|PTK082:ThreadPool.QueueUserWorkItem(M)|};
            }
        }
        """,
        new() { Config = ["puthukkon.mode = aggressive"] });

    [Fact]
    public Task Threads_with_special_needs() => Check(
        """
        using System.Threading;
        class C
        {
            private Thread _t;
            void M()
            {
                var a = new Thread(M); a.SetApartmentState(ApartmentState.STA); a.Start();
                _t = new Thread(M); _t.Priority = ThreadPriority.Highest;
                new Thread(M) { Priority = ThreadPriority.Lowest }.Start();
                new Thread(M, 1000000).Start();
            }
        }
        """);
}
