using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK221Tests : HintTests<PTK221_AssemblyLoadAnalyzer>
{
    protected override string Positive =>
        """
        using System.Reflection;
        class C { object a = {|PTK221:Assembly.LoadFrom("a.dll")|}; object b = Assembly.Load("a"); }
        """;
}
