using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK116Tests : HintTests<PTK116_ManualThrottlingAnalyzer>
{
    protected override string Positive =>
        """
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Mvc;
        class PortsController : ControllerBase { ActionResult M(HttpResponse r) { {|PTK116:r.StatusCode = 429|}; r.StatusCode = 404; return {|PTK116:StatusCode(429)|}; } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.AspNetCore, Stubs.MinimalApi);
}
