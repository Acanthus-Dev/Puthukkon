using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK105Tests : TableRuleTests
{
    protected override string Positive =>
        """
        class {|PTK105:App|} : System.Web.HttpApplication { }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb);
}
