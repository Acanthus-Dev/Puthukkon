using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK100Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.Web;
        class C { string M() => {|PTK100:HttpContext.Current|}.User; string N(HttpContext c) => c.User; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb);
}
