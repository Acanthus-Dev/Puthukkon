using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK214Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.ServiceModel;
        class {|PTK214:Client|} : ClientBase<C> { }
        class C { object a = {|PTK214:new ChannelFactory<C>()|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Wcf);
}
