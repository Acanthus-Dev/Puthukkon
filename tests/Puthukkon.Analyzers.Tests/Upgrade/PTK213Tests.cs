using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK213Tests : TableRuleTests
{
    protected override string Positive =>
        """
        class C { object a = {|PTK213:new System.ServiceModel.ServiceHost(typeof(C))|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Wcf);
}
