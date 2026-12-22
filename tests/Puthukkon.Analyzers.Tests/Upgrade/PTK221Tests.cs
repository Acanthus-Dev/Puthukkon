using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK221Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.Reflection;
        class C { object a = {|PTK221:Assembly.LoadFrom("a.dll")|}; object b = Assembly.Load("a"); }
        """;
}
