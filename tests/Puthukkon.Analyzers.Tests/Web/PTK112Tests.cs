using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK112Tests : TableRuleTests
{
    protected override string Positive =>
        """
        class Startup { public void {|PTK112:Configuration|}(Owin.IAppBuilder app) { } void Other(int n) { } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Owin);
}
