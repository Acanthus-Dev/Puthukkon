using System.Threading.Tasks;
using Puthukkon.Analyzers.Json;

namespace Puthukkon.Analyzers.Tests.Json;

public class PTK053Tests : HintTests<PTK053_ReflectionInLoopAnalyzer>
{
    protected override string Positive =>
        """
        using System.Text.Json;
        class C { void M(string[] l) { foreach (var s in l) {|PTK053:JsonSerializer.Deserialize<C>(s)|}; JsonSerializer.Deserialize<C>(l[0]); } }
        """;
}
