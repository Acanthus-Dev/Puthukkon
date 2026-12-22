using System.Threading.Tasks;
using Puthukkon.Analyzers.Language;

namespace Puthukkon.Analyzers.Tests.Language;

public class PTK174Tests : HintTests<PTK174_ComparerClassAnalyzer>
{
    protected override string Positive =>
        """
        using System.Collections.Generic;
        class {|PTK174:BySize|} : IComparer<string> { public int Compare(string x, string y) => x.Length - y.Length; }
        class ByField : IComparer<string> { private readonly int _n; public int Compare(string x, string y) => _n; }
        class Long : IComparer<string> { public int Compare(string x, string y) { if (x == null) return 0; return 1; } }
        """;
}
