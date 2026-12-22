using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK214Tests : HintTests<PTK214_WcfClientAnalyzer>
{
    protected override string Positive =>
        """
        using System.ServiceModel;
        class {|PTK214:Client|} : ClientBase<C> { }
        class C { object a = {|PTK214:new ChannelFactory<C>()|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Wcf);
}
