using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK211Tests : HintTests<PTK211_AppDomainAnalyzer>
{
    protected override string Positive =>
        """
        class C { object a = {|PTK211:System.AppDomain.CreateDomain("a")|}; object b = System.AppDomain.CurrentDomain; }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };
}
