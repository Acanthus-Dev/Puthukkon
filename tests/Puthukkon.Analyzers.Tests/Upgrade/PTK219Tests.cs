using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK219Tests : HintTests<PTK219_ServerDrawingAnalyzer>
{
    protected override string Positive =>
        """
        using System.Drawing;
        class C { object a = {|PTK219:new Bitmap("a")|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb, Stubs.Drawing);

    [Fact]
    public Task Not_a_server() => Check(
        """
        using System.Drawing;
        class C { object a = new Bitmap("a"); }
        """,
        Stubs.With(Stubs.Drawing));
}
