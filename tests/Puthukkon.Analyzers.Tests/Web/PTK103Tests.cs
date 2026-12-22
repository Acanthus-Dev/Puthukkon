using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;
using Puthukkon.CodeFixes.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK103Tests : RuleTests<PTK103_CreateResponseAnalyzer, PTK103_CreateResponseCodeFix>
{
    protected override string Positive =>
        """
        using System.Net;
        using System.Net.Http;
        using System.Web.Http;
        class PortsController : ApiController { public HttpResponseMessage Get() => {|PTK103:Request.CreateResponse(HttpStatusCode.OK, 5)|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.WebApi);

    [Fact]
    public Task Returns_action_results() => Fix(
        """
        using System.Net;
        using System.Net.Http;
        using System.Web.Http;

        public class PortsController : ApiController
        {
            public HttpResponseMessage Get(int id)
            {
                if (id < 0)
                    return {|PTK103:Request.CreateResponse(HttpStatusCode.NotFound)|};
                return {|PTK103:Request.CreateResponse(HttpStatusCode.OK, id)|}; // found
            }

            public HttpResponseMessage Ping() => {|PTK103:Request.CreateResponse(HttpStatusCode.OK)|};
        }
        """,
        """
        using System.Web.Http;

        public class PortsController : ApiController
        {
            public IHttpActionResult Get(int id)
            {
                if (id < 0)
                    return NotFound();
                return Ok(id); // found
            }

            public IHttpActionResult Ping() => Ok();
        }
        """,
        (Stubs.With(Stubs.WebApi)) with { Config = ["puthukkon.mode = aggressive"] });

    [Fact]
    public Task Mixed_returns_get_a_hint() => Check(
        """
        using System.Net;
        using System.Net.Http;
        using System.Web.Http;
        class PortsController : ApiController
        {
            public HttpResponseMessage Get(int id)
            {
                if (id < 0) return new HttpResponseMessage();
                return {|PTK103:Request.CreateResponse(HttpStatusCode.OK, id)|};
            }
            public HttpResponseMessage Other() => Request.CreateResponse(HttpStatusCode.Conflict);
        }
        class Helper { HttpRequestMessage Request => null!; HttpResponseMessage M() => Request.CreateResponse(HttpStatusCode.OK, 1); }
        """,
        (Stubs.With(Stubs.WebApi)) with { Config = ["puthukkon.mode = aggressive"] });
}
