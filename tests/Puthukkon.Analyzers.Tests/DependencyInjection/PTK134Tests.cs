using System.Threading.Tasks;
using Puthukkon.Analyzers.DependencyInjection;

namespace Puthukkon.Analyzers.Tests.DependencyInjection;

public class PTK134Tests : HintTests<PTK134_StaticSingletonAnalyzer>
{
    protected override string Positive =>
        """
        class Cache { private int _n; private Cache() { } public static Cache {|PTK134:Instance|} { get; } = new Cache(); }
        """;

    [Fact]
    public Task Stateless_and_public() => Check(
        """
        class Null { private Null() { } public static readonly Null Instance = new Null(); }
        class Open { private int _n; public static readonly Open Instance = new Open(); }
        class Other { private int _n; private Other() { } public static string Instance = ""; }
        """);
}
