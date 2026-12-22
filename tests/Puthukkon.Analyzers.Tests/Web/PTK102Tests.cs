using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK102Tests : HintTests<PTK102_WebApiResultsAnalyzer>
{
    protected override string Positive =>
        """
        using System.Net.Http;
        using System.Threading.Tasks;
        using System.Web.Http;
        class {|PTK102:PortsController|} : ApiController { public IHttpActionResult A() => null; public Task<HttpResponseMessage> B() => null; public int N() => 1; }
        class PlainController : ApiController { public int N() => 1; IHttpActionResult Hidden() => null; }
        class Client { public HttpResponseMessage Get() => null; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.WebApi);
}
