using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK101Tests : HintTests<PTK101_WebApiControllerAnalyzer>
{
    protected override string Positive =>
        """
        class {|PTK101:PortsController|} : System.Web.Http.ApiController { }
        class Special : PortsController { }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.WebApi);
}
