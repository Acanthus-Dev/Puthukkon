using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK107Tests : HintTests<PTK107_ExceptionBoilerplateAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        using Microsoft.AspNetCore.Mvc;
        class {|PTK107:PortsController|} : ControllerBase
        {
            public IActionResult A() { try { return Ok(); } catch (Exception) { return StatusCode(500); } }
            public IActionResult B() { try { return Ok(); } catch { return StatusCode(500); } }
        }
        class OnceController : ControllerBase
        {
            public IActionResult A() { try { return Ok(); } catch (Exception) { return StatusCode(500); } }
            public IActionResult B() { try { return Ok(); } catch (FormatException) { return StatusCode(400); } }
        }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.AspNetCore);
}
