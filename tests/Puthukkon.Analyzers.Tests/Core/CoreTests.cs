using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Analyzers.Table;
using Puthukkon.CodeFixes;
using Puthukkon.Core;
using Puthukkon.Core.Json;

namespace Puthukkon.Analyzers.Tests.Core;

public class CompilationCapabilitiesTests
{
    [Fact]
    public async Task Answers_depend_on_the_compilation()
    {
        var modern = CompilationCapabilities.Create(await Analyze.CompileAsync("class C { }"));
        var old = CompilationCapabilities.Create(await Analyze.CompileAsync("class C { }", Target.Net472, LanguageVersion.CSharp7_3));

        Assert.True(modern.HasMember("System.ArgumentNullException", "ThrowIfNull"));
        Assert.False(old.HasMember("System.ArgumentNullException", "ThrowIfNull"));
        Assert.True(modern.HasType("System.Net.Http.Json.HttpClientJsonExtensions"));
        Assert.False(old.HasType("System.Net.Http.Json.HttpClientJsonExtensions"));
        Assert.False(modern.HasMember("No.Such.Type", "X"));
        Assert.Equal(LanguageVersion.CSharp14, modern.LanguageVersion);
        Assert.Equal(LanguageVersion.CSharp7_3, old.LanguageVersion);
    }

    [Fact]
    public async Task Instance_is_cached_per_compilation()
    {
        var compilation = await Analyze.CompileAsync("class C { }");
        Assert.Same(CompilationCapabilities.Create(compilation), CompilationCapabilities.Create(compilation));
    }

    [Fact]
    public async Task Source_polyfills_count_but_private_types_do_not()
    {
        var caps = CompilationCapabilities.Create(await Analyze.CompileAsync("""
            namespace System.Runtime.CompilerServices { internal static class IsExternalInit { } }
            class Outer { private class Hidden { } private void Secret() { } }
            """, Target.Net472));
        Assert.True(caps.HasType("System.Runtime.CompilerServices.IsExternalInit"));
        Assert.False(caps.HasMember("Outer", "Secret"));
    }
}

public class PuthukkonOptionsTests
{
    private sealed class Options(Dictionary<string, string> values) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? value) => values.TryGetValue(key, out value);
    }

    private sealed class Provider(Dictionary<string, string> tree, Dictionary<string, string> global) : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Options(global);
        public override AnalyzerConfigOptions GetOptions(SyntaxTree _) => new Options(tree);
        public override AnalyzerConfigOptions GetOptions(AdditionalText _) => new Options(tree);
    }

    private static PuthukkonOptions Read(Dictionary<string, string> tree, Dictionary<string, string>? global = null) =>
        PuthukkonOptions.For(new AnalyzerOptions([], new Provider(tree, global ?? [])), CSharpSyntaxTree.ParseText(""));

    [Fact]
    public void Defaults()
    {
        var options = Read([]);
        Assert.Equal(PuthukkonMode.Standard, options.Mode);
        Assert.Equal(MvvmStyle.Field, options.MvvmStyle);
        Assert.Equal(JsonTarget.Unspecified, options.JsonTarget);
        Assert.True(options.PreferHttpClientFactory);
        Assert.False(options.IsAggressive);
    }

    [Theory]
    [InlineData("conservative", PuthukkonMode.Conservative)]
    [InlineData(" Aggressive ", PuthukkonMode.Aggressive)]
    [InlineData("nonsense", PuthukkonMode.Standard)]
    public void Mode_is_parsed(string text, PuthukkonMode expected) => Assert.Equal(expected, Read(new() { ["puthukkon.mode"] = text }).Mode);

    [Fact]
    public void Tree_options_win_over_global_options()
    {
        var options = Read(
            new() { ["puthukkon.mode"] = "aggressive" },
            new() { ["puthukkon.mode"] = "conservative", ["puthukkon.json.target"] = "keep_newtonsoft", ["puthukkon.http.prefer_factory"] = "false" });
        Assert.True(options.IsAggressive);
        Assert.Equal(JsonTarget.KeepNewtonsoft, options.JsonTarget);
        Assert.False(options.PreferHttpClientFactory);
    }
}

public class JsonPortabilityTests
{
    [Theory]
    [InlineData("public int A { get; set; } public List<Dictionary<string, Guid?>> B { get; set; }", Portability.Portable, Portability.Portable)]
    [InlineData("public M Self { get; set; } public M[] Many { get; init; }", Portability.Portable, Portability.Portable)]
    [InlineData("public DayOfWeek Day { get; set; }", Portability.NeedsReview, Portability.Portable)]
    [InlineData("public int F;", Portability.NeedsReview, Portability.NeedsReview)]
    [InlineData("public IDisposable I { get; set; }", Portability.NeedsReview, Portability.NeedsReview)]
    [InlineData("public List<int> Items { get; } = new();", Portability.NeedsReview, Portability.Portable)]
    [InlineData("public M(int a) { A = a; } public int A { get; }", Portability.Portable, Portability.Portable)]
    [InlineData("public M(int a) { } public M(string b) { }", Portability.NeedsReview, Portability.Portable)]
    [InlineData("public dynamic D { get; set; }", Portability.NotPortable, Portability.NotPortable)]
    [InlineData("public Newtonsoft.Json.Linq.JObject J { get; set; }", Portability.NotPortable, Portability.NotPortable)]
    [InlineData("[Newtonsoft.Json.JsonIgnore] public int A { get; set; }", Portability.NotPortable, Portability.NotPortable)]
    [InlineData("[System.Runtime.Serialization.DataMember] public int A { get; set; }", Portability.NotPortable, Portability.NotPortable)]
    [InlineData("[System.Text.Json.Serialization.JsonPropertyName(\"a\")] public int A { get; set; }", Portability.NeedsReview, Portability.NeedsReview)]
    [InlineData("public (int, int) T { get; set; }", Portability.NeedsReview, Portability.NeedsReview)]
    public async Task Classifies_models(string members, Portability read, Portability write)
    {
        var compilation = await Analyze.CompileAsync($"using System; using System.Collections.Generic; public class M {{ {members} }}");
        Assert.DoesNotContain(compilation.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);
        var type = compilation.GetTypeByMetadataName("M")!;
        Assert.Equal(read, JsonPortability.Of(type, forRead: true));
        Assert.Equal(write, JsonPortability.Of(type, forRead: false));
    }
}

public class LogMessageTemplateTests
{
    [Theory]
    [InlineData("ms", "Ms")]
    [InlineData("_count", "Count")]
    [InlineData("port.Id", "PortId")]
    [InlineData("a.b.Speed", "Speed")]
    [InlineData("this.x", "X")]
    [InlineData("order.ToString()", "Order")]
    [InlineData("GetName()", "GetName")]
    [InlineData("1 + 2", "Value")]
    public void Names_placeholders(string expression, string expected) =>
        Assert.Equal(expected, LogMessageTemplate.NameFor(SyntaxFactory.ParseExpression(expression)));
}

/// <summary>Keeps descriptors, catalog, docs, release notes and providers in step with each other.</summary>
public class RuleConsistencyTests
{
    private static readonly string Root = FindRoot();

    private static readonly DiagnosticAnalyzer[] Analyzers = Instances<DiagnosticAnalyzer>(typeof(PuthukkonAnalyzer).Assembly);

    private static readonly PuthukkonCodeFixProvider[] Fixes = Instances<PuthukkonCodeFixProvider>(typeof(PuthukkonCodeFixProvider).Assembly);

    public static TheoryData<string> Rules => [.. RuleCatalog.All.Select(r => r.Id)];

    [Theory]
    [MemberData(nameof(Rules))]
    public void Rule_is_complete(string id)
    {
        var rule = RuleCatalog.Find(id)!;
        var analyzer = Assert.Single(Analyzers, a => a.SupportedDiagnostics.Any(d => d.Id == id));
        var descriptor = analyzer.SupportedDiagnostics.Single(d => d.Id == id);

        // "implementation" in rules.json says where the code is; it must be there and nowhere else.
        switch (rule.Implementation)
        {
            case RuleImplementation.Class:
                Assert.Single(analyzer.SupportedDiagnostics);
                Assert.StartsWith(id + "_", analyzer.GetType().Name);
                Assert.Empty(rule.Usages);
                Assert.False(rule.HasFilters);
                break;
            case RuleImplementation.Json:
                Assert.IsType<TableRulesAnalyzer>(analyzer);
                Assert.NotEmpty(rule.Usages);
                Assert.Equal(rule.HasFilters ? RuleTier.UsageFilter : RuleTier.Usage, rule.Tier);
                Assert.DoesNotContain(CheckRules.All, r => r.Descriptor.Id == id);
                break;
            case RuleImplementation.Checks:
                Assert.IsType<TableRulesAnalyzer>(analyzer);
                Assert.Single(CheckRules.All, r => r.Descriptor.Id == id);
                Assert.Equal(RuleTier.Checks, rule.Tier);
                break;
        }

        Assert.Equal(rule.EnabledByDefault, descriptor.IsEnabledByDefault);
        Assert.Equal(rule.Category, descriptor.Category);
        Assert.Equal(rule.Title, descriptor.Title.ToString());
        Assert.Equal(rule.HelpLink, descriptor.HelpLinkUri);
        Assert.Equal(rule.Severity == RuleSeverity.Warning ? DiagnosticSeverity.Warning : DiagnosticSeverity.Info, descriptor.DefaultSeverity);
        Assert.NotEmpty(descriptor.MessageFormat.ToString());
        Assert.NotEmpty(descriptor.Description.ToString());
        Assert.Equal(rule.HasFix ? 1 : 0, Fixes.Count(f => f.RuleId == id));

        var page = File.ReadAllText(Path.Combine(Root, "docs", "rules", id + ".md"));
        Assert.Contains($"# {id} — {rule.Title}", page);
        var off = descriptor.IsEnabledByDefault ? "" : " (off by default)";
        Assert.Contains($"| Default severity | {rule.Severity}{off} |", page);

        var releases = File.ReadAllText(Path.Combine(Root, "src", "Puthukkon.Analyzers", "AnalyzerReleases.Unshipped.md"))
            + File.ReadAllText(Path.Combine(Root, "src", "Puthukkon.Analyzers", "AnalyzerReleases.Shipped.md"));
        Assert.Contains($"{id} | {rule.Category} | {(descriptor.IsEnabledByDefault ? descriptor.DefaultSeverity.ToString() : "Disabled")} |", releases);

        var row = File.ReadLines(Path.Combine(Root, "docs", "02-rules-catalog.md")).First(l => l.StartsWith($"| {id} |", StringComparison.Ordinal));
        Assert.EndsWith("| ✅ |", row);
    }

    [Fact]
    public void Ids_are_unique_and_sorted()
    {
        var ids = RuleCatalog.All.Select(r => r.Id).ToList();
        Assert.Equal(ids.Distinct().Order(StringComparer.Ordinal), ids);
        Assert.All(ids, id => Assert.Matches(new Regex(@"^PTK\d{3}$"), id));
        Assert.Equal(ids.Order(StringComparer.Ordinal), Analyzers.SelectMany(a => a.SupportedDiagnostics).Select(d => d.Id).Order(StringComparer.Ordinal));
        Assert.Null(RuleCatalog.Find("PTK999"));
    }

    [Fact]
    public void Tests_of_table_rules_use_the_table_analyzer()
    {
        var tests = typeof(RuleConsistencyTests).Assembly.GetTypes().Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(TableRuleTests))).Select(t => t.Name[..6]);
        var table = RuleCatalog.All.Where(r => r.Implementation != RuleImplementation.Class).Select(r => r.Id);
        Assert.Equal(table.Order(StringComparer.Ordinal), tests.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Only_rules_about_style_or_migration_are_off_by_default() =>
        Assert.Equal(["PTK109", "PTK191"], Analyzers.SelectMany(a => a.SupportedDiagnostics).Where(d => !d.IsEnabledByDefault).Select(d => d.Id).Order(StringComparer.Ordinal));

    [Fact]
    public void Every_fix_supports_fix_all_and_is_exported()
    {
        foreach (var fix in Fixes)
        {
            Assert.NotNull(fix.GetFixAllProvider());
            Assert.NotEmpty(fix.GetType().GetCustomAttributes(typeof(ExportCodeFixProviderAttribute), false));
        }
    }

    [Fact]
    public void Shipped_assemblies_target_netstandard_and_the_pinned_roslyn()
    {
        foreach (var assembly in new[] { typeof(RuleCatalog).Assembly, typeof(PuthukkonAnalyzer).Assembly, typeof(PuthukkonCodeFixProvider).Assembly })
        {
            var references = assembly.GetReferencedAssemblies();
            Assert.Contains(references, r => r.Name == "netstandard");
            Assert.All(references.Where(r => r.Name!.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal)), r => Assert.Equal(new Version(4, 8, 0, 0), r.Version));
            Assert.NotEmpty(assembly.GetName().GetPublicKeyToken()!);
        }
    }

    private static T[] Instances<T>(System.Reflection.Assembly assembly) =>
        [.. assembly.GetTypes().Where(t => !t.IsAbstract && typeof(T).IsAssignableFrom(t)).Select(t => (T)Activator.CreateInstance(t)!)];

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Puthukkon.slnx")))
            directory = directory.Parent;
        return directory.FullName;
    }
}

/// <summary>Reading <c>rules.json</c> (maintainers) and <c>puthukkon.json</c> (users).</summary>
public class RuleTableTests
{
    private const string Valid = """
        {
          // comments and trailing commas are fine
          "rules": [
            {
              "id": "PTK081", "category": "Concurrency", "title": "T", "severity": "suggestion", "fix": "hint", "tier": "usage",
              "implementation": "json",
              "usages": [ { "kind": "call", "type": "A.B", "members": ["M", "N"] }, { "kind": "new", "type": "A.\u0043" }, ],
            },
          ],
        }
        """;

    [Fact]
    public void Reads_a_rule()
    {
        var rule = Assert.Single(RulesFile.Parse(Valid));
        Assert.Equal(("PTK081", "Concurrency", RuleSeverity.Suggestion, FixKind.Hint, RuleTier.Usage, RuleImplementation.Json, true, ""),
            (rule.Id, rule.Category, rule.Severity, rule.Fix, rule.Tier, rule.Implementation, rule.EnabledByDefault, rule.Requires));
        Assert.Equal([Usage.Call("A.B", "M", "N"), Usage.New("A.C")], rule.Usages.ToArray(), new UsageComparer());
    }

    [Theory]
    [InlineData("\"tier\": \"usage\"", "\"tier\": \"easy\"", "PTK081, \"tier\": \"easy\" is not one of usage, usage-filter, checks, complex")]
    [InlineData("\"fix\": \"hint\",", "\"fix\": \"hint\", \"colour\": 1,", "PTK081, \"colour\": unknown key")]
    [InlineData("\"implementation\": \"json\"", "\"implementation\": \"class\"", "only rules with \"implementation\": \"json\" list usages")]
    [InlineData("\"kind\": \"new\"", "\"kind\": \"make\"", "\"kind\" must be one of new, call, member, derive, attribute")]
    [InlineData("\"kind\": \"new\", \"type\": \"A.\\u0043\"", "\"kind\": \"new\", \"type\": \"A.C\", \"members\": [\"X\"]", "only \"call\" and \"member\" usages name members")]
    [InlineData("\"severity\": \"suggestion\", ", "", "PTK081, \"severity\": must be a non-empty string")]
    [InlineData("\"title\": \"T\"", "\"title\": \"T\" \"x\"", "Expected ',' or '}' (line 5")]
    [InlineData("\"implementation\": \"json\",", "\"implementation\": \"json\", \"skipObsolete\": true,", "a json rule with skipObsolete, onlyIfTypeExists or addPackage is \"usage-filter\"")]
    [InlineData("\"tier\": \"usage\"", "\"tier\": \"usage-filter\"", "a json rule without skipObsolete, onlyIfTypeExists or addPackage is \"usage\"")]
    [InlineData("\"implementation\": \"json\",", "\"implementation\": \"json\", \"skipObsolete\": \"yes\",", "PTK081, \"skipObsolete\": must be true or false")]
    [InlineData("\"implementation\": \"json\",", "\"implementation\": \"json\", \"addPackage\": \"X\",", "\"addPackage\": must be an object with \"package\"")]
    [InlineData("\"implementation\": \"json\",", "\"implementation\": \"json\", \"addPackage\": {\"package\": \"P\"},", "\"addPackage\": must be an object with \"package\"")]
    public void Explains_mistakes(string find, string replace, string message)
    {
        var error = Assert.Throws<FormatException>(() => RulesFile.Parse(Valid.Replace(find, replace)));
        Assert.Contains(message, error.Message);
    }

    [Fact]
    public void Reads_the_filters_of_a_usage_filter_rule()
    {
        var json = Valid
            .Replace("\"tier\": \"usage\"", "\"tier\": \"usage-filter\"")
            .Replace(
                "\"implementation\": \"json\",",
                "\"implementation\": \"json\", \"skipObsolete\": true, \"onlyIfTypeExists\": \"A.New\", \"addPackage\": {\"package\": \"P\", \"unlessTypeExists\": \"P.T\"},");
        var rule = Assert.Single(RulesFile.Parse(json));

        Assert.Equal((RuleTier.UsageFilter, true, "A.New", new PackageNote("P", "P.T")), (rule.Tier, rule.SkipObsolete, rule.OnlyIfTypeExists, rule.AddPackage));
        Assert.True(rule.HasFilters);
    }

    [Fact]
    public void Only_json_rules_have_filters()
    {
        var json = Valid[..Valid.IndexOf("\"implementation\"", StringComparison.Ordinal)]
            + "\"implementation\": \"class\", \"tier\": \"usage-filter\", \"skipObsolete\": true }]}";
        json = json.Replace("\"tier\": \"usage\",", "");
        Assert.Contains("only rules with \"implementation\": \"json\" use skipObsolete", Assert.Throws<FormatException>(() => RulesFile.Parse(json)).Message);
    }

    [Fact]
    public void A_json_rule_must_list_usages()
    {
        var json = Valid[..Valid.IndexOf("\"usages\"", StringComparison.Ordinal)] + "}]}";
        Assert.Contains("must list the APIs it looks for", Assert.Throws<FormatException>(() => RulesFile.Parse(json)).Message);
    }

    [Fact]
    public void Shipped_rules_json_is_valid() => Assert.NotEmpty(RuleCatalog.All);

    [Theory]
    [InlineData("{}", "PTK081", true)]
    [InlineData("""{ "mode": "aggressive" }""", "PTK081", true)]
    [InlineData("""{ "excludeRules": ["ptk081"] }""", "PTK081", false)]
    [InlineData("""{ "excludeRules": ["concurrency"] }""", "PTK081", false)]
    [InlineData("""{ "excludeRules": ["concurrency"] }""", "PTK010", true)]
    [InlineData("""{ "rules": ["Async"] }""", "PTK010", true)]
    [InlineData("""{ "rules": ["Async"] }""", "PTK081", false)]
    [InlineData("""{ "rules": ["Async", "PTK081"], "excludeRules": ["PTK010"] }""", "PTK010", false)]
    [InlineData("""{ "rules": ["Async", "PTK081"], /* comment */ "excludeRules": ["PTK010",], }""", "PTK081", true)]
    [InlineData("""{ "rules": ["NoSuchThing"] }""", "PTK081", false)]
    [InlineData("""{ "excludeRules": ["PTK081" """, "PTK081", true)]
    [InlineData("not json", "PTK081", true)]
    public void Puthukkon_json_turns_rules_on_and_off(string json, string id, bool enabled) =>
        Assert.Equal(enabled, RuleSwitches.Read(json).IsEnabled(id));

    [Theory]
    [InlineData("/repo/puthukkon.json", true)]
    [InlineData(@"C:\repo\Puthukkon.JSON", true)]
    [InlineData("puthukkon.json", true)]
    [InlineData("/repo/my-puthukkon.json", false)]
    [InlineData("/repo/puthukkon.json.bak", false)]
    [InlineData(null, false)]
    public void Finds_the_config_file(string? path, bool expected) => Assert.Equal(expected, RuleSwitches.IsConfigFile(path));

    private sealed class UsageComparer : IEqualityComparer<Usage>
    {
        public bool Equals(Usage? x, Usage? y) => x!.Kind == y!.Kind && x.Type == y.Type && x.Members.SequenceEqual(y.Members);

        public int GetHashCode(Usage obj) => obj.Type.GetHashCode(StringComparison.Ordinal);
    }
}
