using System.Threading.Tasks;
using Puthukkon.Analyzers.DependencyInjection;

namespace Puthukkon.Analyzers.Tests.DependencyInjection;

public class PTK130Tests : HintTests<PTK130_UnityAnalyzer>
{
    protected override string Positive =>
        """
        class C { object c = {|PTK130:new Unity.UnityContainer()|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Containers);
}
