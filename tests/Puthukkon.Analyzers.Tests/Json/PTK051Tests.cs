using System.Threading.Tasks;
using Puthukkon.Analyzers.Json;

namespace Puthukkon.Analyzers.Tests.Json;

public class PTK051Tests : HintTests<PTK051_KnownJsonShapeAnalyzer>
{
    protected override string Positive =>
        """
        using Newtonsoft.Json.Linq;
        class C { string M(string s) { var o = {|PTK051:JObject.Parse(s)|}; return (string)o["name"] + o["id"]; } }
        """;

    [Fact]
    public Task Dynamic_shapes() => Check(
        """
        using Newtonsoft.Json.Linq;
        class C
        {
            object A(string s) { var o = JObject.Parse(s); return o["name"]; }
            object B(string s, string k) { var o = JObject.Parse(s); return o["name"] ?? o[k]; }
            object D(string s) { var o = JObject.Parse(s); o["a"] = 1; o["b"] = 2; return o; }
        }
        """);
}
