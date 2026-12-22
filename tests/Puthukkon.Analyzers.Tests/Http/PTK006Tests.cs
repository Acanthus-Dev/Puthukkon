using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Http;

public class PTK006Tests : TableRuleTests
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
