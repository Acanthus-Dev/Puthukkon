using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK215Tests : HintTests<PTK215_SystemWebLibraryAnalyzer>
{
    protected override string Positive =>
        """
        {|PTK215:using System.Web;|}
        class C { object M() => HttpContext.Current; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb);

    [Fact]
    public Task Web_applications() => Check(
        """
        using System.Web;
        class C { object M() => HttpContext.Current; }
        class App : HttpApplication { }
        """,
        Stubs.With(Stubs.SystemWeb));

    [Fact]
    public Task HttpUtility_exists_everywhere() => Check(
        """
        using System.Web;
        class C { string M() => HttpUtility.HtmlEncode("a"); }
        """,
        Stubs.With(Stubs.SystemWeb));
}
