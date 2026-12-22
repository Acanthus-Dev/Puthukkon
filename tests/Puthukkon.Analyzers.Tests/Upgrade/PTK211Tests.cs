using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK211Tests : TableRuleTests
{
    protected override string Positive =>
        """
        class C { object a = {|PTK211:System.AppDomain.CreateDomain("a")|}; object b = System.AppDomain.CurrentDomain; }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };
}
