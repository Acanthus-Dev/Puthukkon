using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK218Tests : HintTests<PTK218_WindowsOnlyAnalyzer>
{
    protected override string Positive =>
        """
        using System.Diagnostics;
        using Microsoft.Win32;
        class C { object a = {|PTK218:Registry.LocalMachine|}; void M() => {|PTK218:EventLog.WriteEntry("a", "b")|}; }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };

    [Fact]
    public Task Guarded() => Check(
        """
        using System.Runtime.InteropServices;
        using Microsoft.Win32;
        class C { object M() { if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return Registry.LocalMachine; return null; } }
        """,
        new() { Target = Target.Net472 });
}
