using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK217Tests : HintTests<PTK217_ThreadAbortAnalyzer>
{
    protected override string Positive =>
        """
        using System.Threading;
        class C { void M(Thread t) { {|PTK217:t.Abort()|}; t.Join(); } }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };
}
