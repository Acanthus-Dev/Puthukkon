using System.Threading.Tasks;
using Puthukkon.Analyzers.Http;

namespace Puthukkon.Analyzers.Tests.Http;

public class PTK006Tests : HintTests<PTK006_ServicePointManagerAnalyzer>
{
    protected override string Positive =>
        """
        using System.Net;
        class C { void M() { {|PTK006:ServicePointManager.SecurityProtocol|} = SecurityProtocolType.Tls12; } }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };

    [Fact]
    public Task Obsolete_on_modern_dotnet() => Check(
        """
        using System.Net;
        class C { void M() { ServicePointManager.DefaultConnectionLimit = 5; } }
        """);
}
