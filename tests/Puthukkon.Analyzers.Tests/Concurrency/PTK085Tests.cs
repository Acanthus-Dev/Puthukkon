using System.Threading.Tasks;
using Puthukkon.Analyzers.Concurrency;

namespace Puthukkon.Analyzers.Tests.Concurrency;

public class PTK085Tests : HintTests<PTK085_WaitHandleAnalyzer>
{
    protected override string Positive =>
        """
        using System.Threading;
        using System.Threading.Tasks;
        class C { async Task M(ManualResetEvent e, ManualResetEventSlim s) { await Task.Yield(); {|PTK085:e.WaitOne()|}; {|PTK085:s.Wait()|}; } void N(ManualResetEvent e) => e.WaitOne(); }
        """;
}
