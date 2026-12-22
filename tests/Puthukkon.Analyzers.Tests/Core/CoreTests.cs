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
        var descriptor = Assert.Single(analyzer.SupportedDiagnostics);
        Assert.StartsWith(id + "_", analyzer.GetType().Name);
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
        Assert.Equal(ids.Count, Analyzers.Length);
        Assert.Null(RuleCatalog.Find("PTK999"));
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
