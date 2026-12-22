using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;
using Puthukkon.CodeFixes.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK104Tests : RuleTests<PTK104_ModelStateCheckAnalyzer, PTK104_ModelStateCheckCodeFix>
{
    protected override string Positive =>
        """
        using Microsoft.AspNetCore.Mvc;
        class PortsController : ControllerBase { public IActionResult Add() { {|PTK104:if (!ModelState.IsValid) return BadRequest(ModelState);|} return Ok(); } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.AspNetCore);

    [Fact]
    public Task Removes_the_check() => Fix(
        """
        using Microsoft.AspNetCore.Mvc;

        [ApiController]
        public class PortsController : ControllerBase
        {
            public IActionResult Add()
            {
                {|PTK104:if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }|}

                // save
                return Ok();
            }

            public IActionResult Custom()
            {
                if (!ModelState.IsValid)
                    return NotFound();
                return Ok();
            }
        }
        """,
        """
        using Microsoft.AspNetCore.Mvc;

        [ApiController]
        public class PortsController : ControllerBase
        {
            public IActionResult Add()
            {
                // save
                return Ok();
            }

            public IActionResult Custom()
            {
                if (!ModelState.IsValid)
                    return NotFound();
                return Ok();
            }
        }
        """,
        Stubs.With(Stubs.AspNetCore));
}
