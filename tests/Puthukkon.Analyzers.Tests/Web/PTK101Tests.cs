using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK101Tests : TableRuleTests
{
    protected override string Positive =>
        """
        class {|PTK101:PortsController|} : System.Web.Http.ApiController { }
        class Special : PortsController { }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.WebApi);
}
