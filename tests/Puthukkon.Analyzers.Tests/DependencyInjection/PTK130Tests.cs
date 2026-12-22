using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.DependencyInjection;

public class PTK130Tests : TableRuleTests
{
    protected override string Positive =>
        """
        class C { object c = {|PTK130:new Unity.UnityContainer()|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Containers);
}
