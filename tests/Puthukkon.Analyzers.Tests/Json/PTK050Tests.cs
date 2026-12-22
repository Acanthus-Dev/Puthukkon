using System.Threading.Tasks;
using Puthukkon.Analyzers.Json;
using Puthukkon.CodeFixes.Json;

namespace Puthukkon.Analyzers.Tests.Json;

public class PTK050Tests : RuleTests<PTK050_NewtonsoftJsonConvertAnalyzer, PTK050_NewtonsoftJsonConvertCodeFix>
{
    private static readonly TestOptions ToStj = new() { Config = ["puthukkon.json.target = system_text_json"] };

    protected override string Positive => """
        using Newtonsoft.Json;
        public class Port { public int Id { get; set; } }
        class C
        {
            // read
            Port? Read(string json) => {|PTK050:JsonConvert.DeserializeObject<Port>(json)|}; // tail
            string Write(Port port) => {|PTK050:JsonConvert.SerializeObject(port)|};
        }
        """;

    private const string After = """
        using System.Text.Json;
        public class Port { public int Id { get; set; } }
        class C
        {
            // read
            Port? Read(string json) => JsonSerializer.Deserialize<Port>(json, JsonSerializerOptions.Web); // tail
            string Write(Port port) => JsonSerializer.Serialize(port);
        }
        """;

    [Fact]
    public Task Fixes_when_the_target_is_configured() => Fix(Positive, After, ToStj with { OneByOne = OneByOne(After) });

    // Both libraries have a JsonSerializer: until the last Newtonsoft call is gone, the new name stays qualified.
    private static string OneByOne(string after) => after.Replace("=> JsonSerializer.Deserialize", "=> System.Text.Json.JsonSerializer.Deserialize");

    [Fact]
    public Task Uses_web_defaults_before_net9() => Fix(
        Positive,
        Net8After,
        ToStj with { Target = Target.Net80, OneByOne = OneByOne(Net8After) });

    private static readonly string Net8After = After.Replace("JsonSerializerOptions.Web", "new JsonSerializerOptions(JsonSerializerDefaults.Web)");

    [Fact]
    public Task Hint_only_without_target() => Check(Positive);

    [Fact]
    public Task Silent_when_staying_on_newtonsoft() => Check(
        Positive.Replace("{|PTK050:", "").Replace("|}", ""), new() { Config = ["puthukkon.json.target = keep_newtonsoft"] });

    [Fact]
    public Task Newtonsoft_features_get_a_hint() => Check(
        """
        using Newtonsoft.Json;
        using Newtonsoft.Json.Linq;
        class C
        {
            JObject P(string s) => JObject.Parse(s);
            int Read(string json) => {|PTK050:JsonConvert.DeserializeObject<int>(json)|};
            string Write(int port) => {|PTK050:JsonConvert.SerializeObject(port, Formatting.Indented)|};
        }
        """,
        ToStj);

    [Fact]
    public Task Net472_without_package_only_hints() => Check(
        "using Newtonsoft.Json; class C { string W() => {|PTK050:JsonConvert.SerializeObject(1)|}; }",
        ToStj with { Target = Target.Net472Newtonsoft });
}
