using System.Threading.Tasks;
using Puthukkon.Analyzers.Language;

namespace Puthukkon.Analyzers.Tests.Language;

public class PTK095Tests : HintTests<PTK095_CloneableAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        class {|PTK095:Port|} : ICloneable { public string Name { get; set; } public object Clone() => MemberwiseClone(); }
        class Buffer : ICloneable { private int[] _d; public int N { get; set; } public object Clone() => new Buffer(); }
        """;
}
