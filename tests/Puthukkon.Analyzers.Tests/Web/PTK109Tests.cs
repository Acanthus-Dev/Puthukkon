using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK109Tests : HintTests<PTK109_SimpleControllerAnalyzer>
{
    protected override string Positive =>
        """
        using Microsoft.AspNetCore.Mvc;
        [ApiController] class {|PTK109:PortsController|} : ControllerBase { public ActionResult Get() => Ok(); }
        [ApiController] class BigController : ControllerBase { public ActionResult Get() { var x = 5; return Ok(x); } }
        """;

    protected override TestOptions Options => (Stubs.With(Stubs.AspNetCore, Stubs.MinimalApi)) with { Config = ["dotnet_diagnostic.PTK109.severity = suggestion"] };
}
