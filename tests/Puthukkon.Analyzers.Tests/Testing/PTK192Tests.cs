using System.Threading.Tasks;
using Puthukkon.Analyzers.Testing;

namespace Puthukkon.Analyzers.Tests.Testing;

public class PTK192Tests : HintTests<PTK192_SleepInTestAnalyzer>
{
    protected override string Positive =>
        """
        using System.Threading;
        using System.Threading.Tasks;
        using Xunit;
        class T { [Fact] async Task A() { {|PTK192:Thread.Sleep(5)|}; await {|PTK192:Task.Delay(5)|}; } void Helper() => Thread.Sleep(5); }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Xunit);
}
