using System.Threading.Tasks;
using Puthukkon.Analyzers.Concurrency;

namespace Puthukkon.Analyzers.Tests.Concurrency;

public class PTK083Tests : HintTests<PTK083_TimerServiceAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        using System.Threading;
        class C
        {
            object a = {|PTK083:new Timer(_ => { }, null, 0, 5)|};
            object b = {|PTK083:new System.Timers.Timer(5)|};
            object c = new Timer(_ => { }, null, 5, Timeout.Infinite);
            object d = new Timer(_ => { }, null, TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Hosting);
}
