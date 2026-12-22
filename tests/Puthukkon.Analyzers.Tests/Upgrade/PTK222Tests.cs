using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK222Tests : HintTests<PTK222_QueueWorkItemAnalyzer>
{
    protected override string Positive =>
        """
        using System.Web.Hosting;
        class C { void M() => {|PTK222:HostingEnvironment.QueueBackgroundWorkItem(_ => { })|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb);
}
