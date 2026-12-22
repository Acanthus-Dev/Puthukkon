using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK106Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.Web.Http;
        [{|PTK106:RoutePrefix("api")|}] class PortsController : ApiController { [System.Obsolete] void M() { } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.WebApi);
}
