using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Puthukkon.Analyzers.Http;
using Puthukkon.CodeFixes.Http;

namespace Puthukkon.Analyzers.Tests.Http;

public class PTK001Tests : RuleTests<PTK001_ManualJsonDeserializationAnalyzer, PTK001_ManualJsonDeserializationCodeFix>
{
    protected override string Positive => Wrap("""
        var json = await response.Content.ReadAsStringAsync();
                return {|PTK001:JsonConvert.DeserializeObject<Port>(json)|};
        """);

    private static string Wrap(string body, string members = "", string usings = "using Newtonsoft.Json;\n") => $$"""
        using System;
        using System.Net.Http;
        using System.Threading;
        using System.Threading.Tasks;
        {{usings}}
        public class Port { public int Id { get; set; } public string? Name { get; set; } {{members}} }
        class C
        {
            async Task<Port?> M(HttpClient client, HttpResponseMessage response, string url, CancellationToken ct)
            {
                {{body}}
            }
        }
        """;

    private static string Fixed(string body) => Wrap(body, usings: "").Replace("using System.Net.Http;\n", "using System.Net.Http;\nusing System.Net.Http.Json;\n");

    [Fact]
    public Task Full_chain_becomes_GetFromJsonAsync() => Fix(
        Wrap("""
            // get it
                    var r = await client.GetAsync(url);
                    r.EnsureSuccessStatusCode();
                    // read it
                    var json = await r.Content.ReadAsStringAsync();
                    var port = {|PTK001:JsonConvert.DeserializeObject<Port>(json)|}; // done
                    return port;
            """),
        Fixed("""
            // get it
                    // read it
                    var port = await client.GetFromJsonAsync<Port>(url); // done
                    return port;
            """));

    [Fact]
    public Task Chain_variants() => Fix(
        Wrap("""
            using var a = await client.GetAsync($"ports/{url}", ct).ConfigureAwait(false);
                    var ja = await a.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                    a.EnsureSuccessStatusCode();
                    var pa = {|PTK001:JsonConvert.DeserializeObject<Port>(ja)|}!;
                    var b = await client.GetAsync(url);
                    b.EnsureSuccessStatusCode();
                    return {|PTK001:JsonConvert.DeserializeObject<Port>(await b.Content.ReadAsStringAsync())|} ?? pa;
            """),
        Fixed("""
            var pa = (await client.GetFromJsonAsync<Port>($"ports/{url}", ct).ConfigureAwait(false))!;
                    return await client.GetFromJsonAsync<Port>(url) ?? pa;
            """));

    [Fact]
    public Task Keeps_the_response_when_it_is_needed() => Fix(
        Wrap("""
            var a = await client.GetAsync(url);
                    var ja = await a.Content.ReadAsStringAsync();
                    var pa = {|PTK001:JsonConvert.DeserializeObject<Port>(ja)|};
                    var b = await client.GetAsync(url);
                    b.EnsureSuccessStatusCode();
                    var jb = await b.Content.ReadAsStringAsync(ct);
                    var pb = {|PTK001:JsonConvert.DeserializeObject<Port>(jb)|};
                    Console.WriteLine(b.StatusCode);
                    if (b.IsSuccessStatusCode)
                        return {|PTK001:JsonConvert.DeserializeObject<Port>(await response.Content.ReadAsStringAsync())|};
                    return pa ?? pb;
            """),
        Fixed("""
            var a = await client.GetAsync(url);
                    var pa = await a.Content.ReadFromJsonAsync<Port>();
                    var b = await client.GetAsync(url);
                    b.EnsureSuccessStatusCode();
                    var pb = await b.Content.ReadFromJsonAsync<Port>(cancellationToken: ct);
                    Console.WriteLine(b.StatusCode);
                    if (b.IsSuccessStatusCode)
                        return await response.Content.ReadFromJsonAsync<Port>();
                    return pa ?? pb;
            """));

    [Fact]
    public Task Keeps_System_Text_Json_options() => Fix(
        """
        using System.Net.Http;
        using System.Text.Json;
        using System.Threading.Tasks;
        class C
        {
            static readonly JsonSerializerOptions Options = new();
            async Task<int[]?> M(HttpClient client)
            {
                var r = await client.GetAsync("x");
                r.EnsureSuccessStatusCode();
                var json = await r.Content.ReadAsStringAsync();
                return {|PTK001:JsonSerializer.Deserialize<int[]>(json, Options)|};
            }
        }
        """,
        """
        using System.Net.Http;
        using System.Net.Http.Json;
        using System.Text.Json;
        using System.Threading.Tasks;
        class C
        {
            static readonly JsonSerializerOptions Options = new();
            async Task<int[]?> M(HttpClient client)
            {
                return await client.GetFromJsonAsync<int[]>("x", Options);
            }
        }
        """);

    [Fact]
    public Task Ignores_json_used_elsewhere_and_look_alikes() => Check(Wrap("""
        var json = await response.Content.ReadAsStringAsync();
                Console.WriteLine(json);
                var a = JsonConvert.DeserializeObject<Port>(json);
                var logged = await response.Content.ReadAsStringAsync();
                var b = JsonConvert.DeserializeObject<Port>(logged);
                Console.WriteLine(logged);
                var c = JsonConvert.DeserializeObject<Port>(url);
                var text = await client.GetStringAsync(url);
                return JsonConvert.DeserializeObject<Port>(text);
        """));

    [Theory]
    [InlineData("[JsonProperty(\"x\")] public int X { get; set; }")]
    [InlineData("public DayOfWeek Day { get; set; }")]
    [InlineData("public int Field;")]
    [InlineData("public object? Any { get; set; }")]
    [InlineData("public int Hidden { get; private set; }")]
    public Task Models_that_need_Newtonsoft_get_a_hint(string member) => Check(Wrap("""
        var json = await response.Content.ReadAsStringAsync();
                return {|PTK001:JsonConvert.DeserializeObject<Port>(json)|};
        """, member));

    [Fact]
    public Task Settings_and_Newtonsoft_catch_get_a_hint() => Check(Wrap("""
        try
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return {|PTK001:JsonConvert.DeserializeObject<Port>(json)|};
                }
                catch (JsonException) { }
                var again = await response.Content.ReadAsStringAsync();
                return {|PTK001:JsonConvert.DeserializeObject<Port>(again, new JsonSerializerSettings())|};
        """), Aggressive);

    [Fact]
    public Task Aggressive_mode_fixes_models_that_need_review() => Fix(
        Wrap("""
            var json = await response.Content.ReadAsStringAsync();
                    return {|PTK001:JsonConvert.DeserializeObject<Port>(json)|};
            """, "public DayOfWeek Day { get; set; }"),
        Wrap("return await response.Content.ReadFromJsonAsync<Port>();", "public DayOfWeek Day { get; set; }", "")
            .Replace("using System.Net.Http;\n", "using System.Net.Http;\nusing System.Net.Http.Json;\n"),
        Aggressive);

    private const string Old = """
        using System.Net.Http;
        using System.Threading.Tasks;
        using Newtonsoft.Json;
        class C
        {
            async Task<int[]> M(HttpClient client)
            {
                var r = await client.GetAsync("x");
                r.EnsureSuccessStatusCode();
                var json = await r.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<int[]>(json);
            }
        }
        """;

    [Fact]
    public Task Net472_with_package_gets_the_full_fix() => Fix(
        Old.Replace("JsonConvert.DeserializeObject<int[]>(json)", "{|PTK001:JsonConvert.DeserializeObject<int[]>(json)|}"),
        """
        using System.Net.Http;
        using System.Net.Http.Json;
        using System.Threading.Tasks;
        class C
        {
            async Task<int[]> M(HttpClient client)
            {
                return await client.GetFromJsonAsync<int[]>("x");
            }
        }
        """,
        Target.Net472Packages);

    [Fact]
    public Task Net472_without_package_reports_info() => Check(Old, new()
    {
        Target = Target.Net472Newtonsoft,
        Expected =
        [
            new DiagnosticResult("PTK001", DiagnosticSeverity.Info).WithSpan("/0/Test0.cs", 11, 16, 11, 58)
                .WithArguments("GetFromJsonAsync", " (add package System.Net.Http.Json to enable this)"),
        ],
    });
}
