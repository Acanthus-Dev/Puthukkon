using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK115Tests : HintTests<PTK115_HealthControllerAnalyzer>
{
    protected override string Positive =>
        """
        using Microsoft.AspNetCore.Mvc;
        class {|PTK115:HealthController|} : ControllerBase { }
        class PortsController : ControllerBase { }
        class HealthCheckController { }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.AspNetCore);
}
