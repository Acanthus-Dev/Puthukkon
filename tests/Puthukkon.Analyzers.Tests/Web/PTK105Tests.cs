using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK105Tests : HintTests<PTK105_GlobalAsaxAnalyzer>
{
    protected override string Positive =>
        """
        class {|PTK105:App|} : System.Web.HttpApplication { }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb);
}
