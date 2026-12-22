using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK222Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.Web.Hosting;
        class C { void M() => {|PTK222:HostingEnvironment.QueueBackgroundWorkItem(_ => { })|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb);
}
