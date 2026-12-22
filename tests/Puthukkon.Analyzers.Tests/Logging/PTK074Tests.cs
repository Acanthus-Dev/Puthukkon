using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Puthukkon.Analyzers.Logging;

namespace Puthukkon.Analyzers.Tests.Logging;

public class PTK074Tests : HintTests<PTK074_StaticSerilogAnalyzer>
{
    protected override string Positive =>
        """
        using Serilog;
        class C { void M() { {|PTK074:Log.Information("a")|}; Log.CloseAndFlush(); } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Serilog);

    [Fact]
    public Task Applications() => Check(
        """
        using Serilog;
        class C { static void Main() { Log.Information("a"); } }
        """,
        (Stubs.With(Stubs.Serilog)) with { Output = OutputKind.ConsoleApplication });
}
