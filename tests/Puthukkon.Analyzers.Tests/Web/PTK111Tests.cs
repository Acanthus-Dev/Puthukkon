using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK111Tests : HintTests<PTK111_MapPathAnalyzer>
{
    protected override string Positive =>
        """
        using System.Web;
        using System.Web.Hosting;
        class C { string M(HttpContext c) => {|PTK111:c.Server.MapPath("~/a")|} + {|PTK111:HostingEnvironment.MapPath("~/a")|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb);
}
