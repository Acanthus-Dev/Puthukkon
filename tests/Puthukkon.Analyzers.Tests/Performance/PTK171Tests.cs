using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Performance;

public class PTK171Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.Collections;
        class C { object a = {|PTK171:new ArrayList()|} { 1 }; Hashtable b = {|PTK171:new(5)|}; object M(ArrayList l) => l[0]; }
        """;
}
