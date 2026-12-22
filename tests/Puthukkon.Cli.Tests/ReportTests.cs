using System.Text.Json;
using Json.Schema;

namespace Puthukkon.Cli.Tests;

public class ReportTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, JsonSchema> Schemas = new();

    private static Finding Finding(string rule, ReportSeverity severity, string file, int line, bool fixable = false, string code = "x", string? key = null) =>
        new(rule, severity, file, line, 5, line, 9, $"Message for <{rule}>", fixable, BaselineFile.Fingerprint(rule, file, code), key);

    private static Report Sample(BaselineFile? baseline = null, ReportSeverity minimum = ReportSeverity.Suggestion, params Finding[] more)
    {
        Finding[] web =
        [
            Finding("PTK001", ReportSeverity.Warning, "Web/My File.cs", 10, fixable: true),
            Finding("PTK001", ReportSeverity.Warning, "Web/My File.cs", 20, fixable: true),
            Finding("PTK030", ReportSeverity.Info, "Web/Config.cs", 3, key: "Timeout"),
            .. more,
        ];
        Finding[] lib = [Finding("PTK013", ReportSeverity.Suggestion, "Lib/A.cs", 1), Finding("PTK020", ReportSeverity.Error, "Lib/A.cs", 2, fixable: true)];
        return ReportBuilder.Build("1.2.3", Now, "Shop.slnx", "standard",
            [Project("Lib", 500, lib), Project("Web", 1500, web)], minimum, baseline);

        static ProjectReport Project(string name, int lines, Finding[] findings) =>
            new(name, $"{name}/{name}.csproj", [], Scoring.Calculate(lines, findings.Select(f => (f.RuleId, f.Severity))), findings);
    }

    [Fact]
    public Task Json() => Verify(new JsonReportWriter().Render(Sample(minimum: ReportSeverity.Info)));

    [Fact]
    public Task Sarif() => Verify(new SarifReportWriter().Render(Sample()));

    [Fact]
    public Task Html() => Verify(new HtmlReportWriter().Render(Sample()), "html");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Json_matches_its_schema(bool compare)
    {
        var report = Sample(minimum: ReportSeverity.Info);
        AssertValid("report.v1.json", new JsonReportWriter().Render(compare ? ReportBuilder.Compare(report, report) : report));
    }

    [Fact]
    public void Sarif_matches_the_official_schema()
    {
        var sarif = new SarifReportWriter().Render(Sample());
        AssertValid("sarif-2.1.0.json", sarif);

        // Proves that the schema check can fail.
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertValid("sarif-2.1.0.json", sarif.Replace("\"note\"", "\"wrong\"")));
    }

    [Fact]
    public void Html_needs_nothing_from_the_network()
    {
        var html = new HtmlReportWriter().Render(Sample());
        Assert.DoesNotContain("src=", html);
        Assert.DoesNotContain("<link", html);
        Assert.DoesNotContain("@import", html);
    }

    [Fact]
    public void Baseline_hides_known_findings_but_not_a_second_copy()
    {
        var known = BaselineFile.From(Sample(minimum: ReportSeverity.Info).Findings);
        var report = Sample(known, ReportSeverity.Info, Finding("PTK001", ReportSeverity.Warning, "Web/My File.cs", 30));

        Assert.Equal(30, Assert.Single(report.Findings).Line);
        Assert.Equal(5, report.Suppressed);
    }

    [Fact]
    public void Score_ignores_severity_filter_and_baseline()
    {
        var all = Sample(minimum: ReportSeverity.Info);
        Assert.Equal(all.Score.Value, Sample(BaselineFile.From(all.Findings), ReportSeverity.Warning).Score.Value);
    }

    [Fact]
    public void Compare_counts_new_fixed_and_remaining()
    {
        var previous = Sample();
        var current = Sample(more: [Finding("PTK012", ReportSeverity.Warning, "Web/New.cs", 1)]);

        var comparison = ReportBuilder.Compare(current, previous).Comparison!;
        Assert.Equal((1, 0, 4), (comparison.New, comparison.Fixed, comparison.Remaining));
        Assert.Equal(["PTK012 Web/New.cs:1:5"], comparison.NewFindings);
        Assert.True(comparison.ScoreChange < 0);

        var back = ReportBuilder.Compare(previous, current).Comparison!;
        Assert.Equal((0, 1, 4), (back.New, back.Fixed, back.Remaining));
    }

    [Fact]
    public async Task Report_command_renders_saved_json()
    {
        using var folder = new TempFolder();
        folder.Write("old.json", new JsonReportWriter().Render(Sample(more: [Finding("PTK012", ReportSeverity.Warning, "Web/Old.cs", 1)])));
        folder.Write("new.json", new JsonReportWriter().Render(Sample()));
        var host = new TestHost(folder.Path);

        Assert.Equal(0, await host.RunAsync("report", "new.json", "--report", "console,html,sarif", "--output", "out", "--compare", "old.json"));

        Assert.True(File.Exists(folder.File("out/puthukkon-report.html")));
        Assert.True(File.Exists(folder.File("out/puthukkon.sarif")));
        await Verify(host.Out.Replace(folder.Path, "{folder}").Replace('\\', '/'));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("""{ "schemaVersion": 2 }""")]
    public async Task Report_command_rejects_other_files(string content)
    {
        using var folder = new TempFolder();
        folder.Write("r.json", content);
        Assert.Equal(ExitCodes.InvalidArguments, await new TestHost(folder.Path).RunAsync("report", "r.json"));
    }

    internal static void AssertValid(string schemaFile, string json)
    {
        // Parsing registers the schema globally, which works only once.
        // The SARIF schema is draft 4, which the library does not know; it only uses keywords that draft 7 has too.
        var schema = Schemas.GetOrAdd(schemaFile, f => JsonSchema.FromText(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schemas", f))
            .Replace("http://json-schema.org/draft-04/schema#", "http://json-schema.org/draft-07/schema#")
            .Replace("\"id\": \"https://docs.oasis-open.org", "\"$id\": \"https://docs.oasis-open.org")));
        using var document = JsonDocument.Parse(json);
        var result = schema.Evaluate(document.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        var errors = (result.Details ?? []).Where(d => d.Errors is not null).SelectMany(d => d.Errors!.Select(e => $"{d.InstanceLocation}: {e.Value}"));
        Assert.True(result.IsValid, string.Join('\n', errors));
    }
}
