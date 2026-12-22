using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK213Tests : HintTests<PTK213_ServiceHostAnalyzer>
{
    protected override string Positive =>
        """
        class C { object a = {|PTK213:new System.ServiceModel.ServiceHost(typeof(C))|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Wcf);
}
