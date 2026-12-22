using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK217Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.Threading;
        class C { void M(Thread t) { {|PTK217:t.Abort()|}; t.Join(); } }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };
}
