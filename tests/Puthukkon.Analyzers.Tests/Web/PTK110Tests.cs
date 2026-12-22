using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK110Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.Web;
        class C { object M(HttpContext c) { {|PTK110:c.Session["b"]|} = 1; return {|PTK110:c.Session["a"]|}; } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb);
}
