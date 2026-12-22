using System.Threading.Tasks;
using Puthukkon.Analyzers.Performance;

namespace Puthukkon.Analyzers.Tests.Performance;

public class PTK171Tests : HintTests<PTK171_NonGenericCollectionAnalyzer>
{
    protected override string Positive =>
        """
        using System.Collections;
        class C { object a = {|PTK171:new ArrayList()|} { 1 }; Hashtable b = {|PTK171:new(5)|}; object M(ArrayList l) => l[0]; }
        """;
}
