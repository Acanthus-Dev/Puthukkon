using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Puthukkon.Analyzers.Http;
using Puthukkon.CodeFixes.Http;

namespace Puthukkon.Analyzers.Tests.Http;

public class PTK002Tests : RuleTests<PTK002_ManualJsonContentAnalyzer, PTK002_ManualJsonContentCodeFix>
{
    private const string Usings = "using System.Net.Http;\nusing System.Text;\nusing System.Threading;\nusing System.Threading.Tasks;\nusing Newtonsoft.Json;\n";
    private const string FixedUsings = "using System.Net.Http;\nusing System.Net.Http.Json;\nusing System.Text.Json;\nusing System.Threading;\nusing System.Threading.Tasks;\n";

    protected override string Positive => Wrap("""
        await {|PTK002:client.PostAsync("x", new StringContent(JsonConvert.SerializeObject(port), Encoding.UTF8, "application/json"))|};
        """);

    private static string Wrap(string body, string usings = Usings, string member = "") => $$"""
        {{usings}}public class Port { public int Id { get; set; } {{member}} }
        class C
        {
            async Task M(HttpClient client, Port port, CancellationToken ct)
            {
                {{body}}
            }
        }
        """;

    private const string Body = """
        // send
                var json = JsonConvert.SerializeObject(port);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await {|PTK002:client.PostAsync("ports", content)|}; // sent
                using var put = new StringContent(JsonConvert.SerializeObject(new { port.Id }), Encoding.UTF8, "application/json");
                await {|PTK002:client.PutAsync("ports", put, ct)|};
                await {|PTK002:client.PatchAsync("ports", new StringContent(JsonConvert.SerializeObject(port), Encoding.UTF8, "application/json"))|};
        """;

    [Fact]
    public Task Standard_mode_keeps_property_names() => Fix(Wrap(Body), Wrap("""
        // send
                var response = await client.PostAsJsonAsync("ports", port, JsonSerializerOptions.Default); // sent
                await client.PutAsJsonAsync("ports", new { port.Id }, JsonSerializerOptions.Default, ct);
                await client.PatchAsJsonAsync("ports", port, JsonSerializerOptions.Default);
        """, FixedUsings));

    [Fact]
    public Task Aggressive_mode_uses_the_short_form() => Fix(Wrap(Body), Wrap("""
        // send
                var response = await client.PostAsJsonAsync("ports", port); // sent
                await client.PutAsJsonAsync("ports", new { port.Id }, ct);
                await client.PatchAsJsonAsync("ports", port);
        """, FixedUsings.Replace("using System.Text.Json;\n", "")), Aggressive);

    [Fact]
    public Task Keeps_explicit_options_and_type() => Fix(
        """
        using System.Net.Http;
        using System.Text;
        using System.Text.Json;
        using System.Threading.Tasks;
        class C
        {
            Task M(HttpClient client, JsonSerializerOptions o) =>
                {|PTK002:client.PostAsync("x", new StringContent(JsonSerializer.Serialize<object>(1, o), Encoding.UTF8, "application/json"))|};
        }
        """,
        """
        using System.Net.Http;
        using System.Net.Http.Json;
        using System.Text.Json;
        using System.Threading.Tasks;
        class C
        {
            Task M(HttpClient client, JsonSerializerOptions o) =>
                client.PostAsJsonAsync<object>("x", 1, o);
        }
        """);

    [Fact]
    public Task Ignores_look_alikes() => Check(Wrap("""
        var json = JsonConvert.SerializeObject(port);
                System.Console.WriteLine(json);
                await client.PostAsync("x", new StringContent(json, Encoding.UTF8, "application/json"));
                await client.PostAsync("x", new StringContent(JsonConvert.SerializeObject(port)));
                await client.PostAsync("x", new StringContent(JsonConvert.SerializeObject(port), Encoding.UTF8, "text/plain"));
                await client.PostAsync("x", new StringContent(JsonConvert.SerializeObject(port), Encoding.ASCII, "application/json"));
                await client.PostAsync("x", new StringContent("{}", Encoding.UTF8, "application/json"));
                await client.PostAsync("x", null);
        """));

    [Theory]
    [InlineData("JsonConvert.SerializeObject(port, Formatting.Indented)", "")]
    [InlineData("JsonConvert.SerializeObject(port)", "[JsonIgnore] public int Secret { get; set; }")]
    public Task Newtonsoft_specific_code_gets_a_hint(string serialize, string member) => Check(Wrap(
        $$"""await {|PTK002:client.PostAsync("x", new StringContent({{serialize}}, Encoding.UTF8, "application/json"))|};""", member: member));

    private const string Old = """
        using System.Net.Http;
        using System.Text;
        using System.Threading.Tasks;
        using Newtonsoft.Json;
        class C
        {
            Task M(HttpClient client) => client.PostAsync("x", new StringContent(JsonConvert.SerializeObject(1), Encoding.UTF8, "application/json"));
        }
        """;

    [Fact]
    public Task Net472_with_package() => Fix(
        Old.Replace("client.PostAsync(", "{|PTK002:client.PostAsync(").Replace("\"));", "\"))|};"),
        """
        using System.Net.Http;
        using System.Net.Http.Json;
        using System.Text.Json;
        using System.Threading.Tasks;
        class C
        {
            Task M(HttpClient client) => client.PostAsJsonAsync("x", 1, JsonSerializerOptions.Default);
        }
        """,
        Target.Net472Packages);

    [Fact]
    public Task Net472_without_package_reports_info() => Check(Old, new()
    {
        Target = Target.Net472Newtonsoft,
        Expected =
        [
            new DiagnosticResult("PTK002", DiagnosticSeverity.Info).WithSpan("/0/Test0.cs", 7, 34, 7, 141)
                .WithArguments("PostAsJsonAsync", " (add package System.Net.Http.Json to enable this)"),
        ],
    });
}
