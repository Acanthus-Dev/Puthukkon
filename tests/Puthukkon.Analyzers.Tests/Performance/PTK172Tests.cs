using System.Threading.Tasks;
using Puthukkon.Analyzers.Performance;

namespace Puthukkon.Analyzers.Tests.Performance;

public class PTK172Tests : HintTests<PTK172_FrozenLookupAnalyzer>
{
    protected override string Positive =>
        """
        using System.Collections.Generic;
        class C
        {
            private static readonly Dictionary<string, int> {|PTK172:Codes|} = new() { ["a"] = 1 };
            private static readonly HashSet<int> {|PTK172:Set|} = new HashSet<int> { 1, 2 };
            private static readonly HashSet<int> Changed = new HashSet<int> { 1 };
            private static readonly HashSet<int> Empty = new HashSet<int>();
            bool M(string s) => Codes.TryGetValue(s, out var n) && C.Set.Contains(n) && Codes["a"] == 1 && Changed.Add(1) && Empty.Contains(1);
        }
        """;
}
