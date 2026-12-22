using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK210Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.Runtime.Serialization.Formatters.Binary;
        class C { object a = {|PTK210:new BinaryFormatter()|}; }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };

    [Fact]
    public Task Obsolete_on_modern_dotnet() => Check(
        """
        #pragma warning disable SYSLIB0011
        using System.Runtime.Serialization.Formatters.Binary;
        class C { object a = new BinaryFormatter(); }
        """,
        new() { Target = Target.Net80 });
}
