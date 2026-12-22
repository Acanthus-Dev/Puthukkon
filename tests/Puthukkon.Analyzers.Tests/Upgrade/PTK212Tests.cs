using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK212Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System;
        using System.Runtime.Remoting;
        class {|PTK212:Server|} : MarshalByRefObject { void M() => {|PTK212:RemotingServices.Marshal(this)|}; }
        class S : System.IO.MemoryStream { }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };

    [Fact]
    public Task Nothing_to_do_on_modern_dotnet() => Check(
        """
        class Server : System.MarshalByRefObject { }
        """);
}
