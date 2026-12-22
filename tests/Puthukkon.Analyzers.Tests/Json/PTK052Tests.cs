using System.Threading.Tasks;
using Puthukkon.Analyzers.Json;
using Puthukkon.CodeFixes.Json;

namespace Puthukkon.Analyzers.Tests.Json;

public class PTK052Tests : RuleTests<PTK052_LegacySerializerAnalyzer, PTK052_LegacySerializerCodeFix>
{
    protected override string Positive =>
        """
        using System.Web.Script.Serialization;
        class C { string M(object o) => {|PTK052:new JavaScriptSerializer()|}.Serialize(o); }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb);

    [Fact]
    public Task Uses_JsonSerializer() => Fix(
        """
        using System.Runtime.Serialization.Json;
        using System.Web.Script.Serialization;
        class C
        {
            int M(object o)
            {
                var s = {|PTK052:new JavaScriptSerializer()|};
                var j = {|PTK052:new JavaScriptSerializer()|}.Serialize(o) + s.Serialize(o) + {|PTK052:new DataContractJsonSerializer(typeof(C))|};
                return {|PTK052:new JavaScriptSerializer()|}.Deserialize<int>(j); // n
            }
        }
        """,
        """
        using System.Runtime.Serialization.Json;
        using System.Text.Json;
        using System.Web.Script.Serialization;
        class C
        {
            int M(object o)
            {
                var s = {|PTK052:new JavaScriptSerializer()|};
                var j = JsonSerializer.Serialize(o) + s.Serialize(o) + {|PTK052:new DataContractJsonSerializer(typeof(C))|};
                return JsonSerializer.Deserialize<int>(j); // n
            }
        }
        """,
        (Stubs.With(Stubs.SystemWeb)) with { Config = ["puthukkon.mode = aggressive"] });
}
