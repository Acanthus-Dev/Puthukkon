using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace Puthukkon.Analyzers.Tests;

/// <summary>Options of one verification.</summary>
public sealed record TestOptions
{
    public Target Target { get; init; } = Target.Net100;
    public LanguageVersion? Language { get; init; }
    public OutputKind Output { get; init; } = OutputKind.DynamicallyLinkedLibrary;
    public string FileName { get; init; } = "/0/Test0.cs";
    public CompilerDiagnostics Compiler { get; init; } = CompilerDiagnostics.Errors;

    /// <summary>Lines for <c>[*.cs]</c> in .editorconfig.</summary>
    public string[] Config { get; init; } = [];

    /// <summary>Additional source files (no markup).</summary>
    public string[] Extra { get; init; } = [];

    /// <summary>Severity or message checks; when empty the markup alone decides.</summary>
    public DiagnosticResult[] Expected { get; init; } = [];

    /// <summary>Result of applying the fixes one at a time, when it differs from the fix-all result.</summary>
    public string? OneByOne { get; init; }

    /// <summary>Runs the toolkit's source generators, so generated members resolve.</summary>
    public bool Generators { get; init; }

    /// <summary>Content of a <c>puthukkon.json</c> passed as an additional file, like the package does.</summary>
    public string? PuthukkonJson { get; init; }

    /// <summary>The rule under test; the other rules of an analyzer that runs several are turned off.</summary>
    public string? Only { get; init; }

    public static implicit operator TestOptions(Target target) => new() { Target = target };

    internal string EditorConfig => "root = true\n\n[*.cs]\nend_of_line = lf\n" + string.Join("\n", Config) + "\n";

    internal LanguageVersion EffectiveLanguage => Language ?? Target switch
    {
        Target.Net472 or Target.Net472Newtonsoft or Target.Net472Packages => LanguageVersion.CSharp7_3,
        Target.Net80 => LanguageVersion.CSharp12,
        _ => LanguageVersion.CSharp14,
    };
}

/// <summary>Runs a rule on in-memory source and compares diagnostics and fixed code.</summary>
public static class Verify<TAnalyzer, TFix>
    where TAnalyzer : DiagnosticAnalyzer, new()
    where TFix : CodeFixProvider, new()
{
    /// <summary>Checks that exactly the marked spans are reported.</summary>
    public static Task Diagnostics(string source, TestOptions? options = null) => Fix(source, null, options);

    /// <summary>Checks the diagnostics and the fixed source, both one by one and with fix-all.</summary>
    /// <param name="before">Source with <c>{|PTKnnn:...|}</c> markup.</param>
    /// <param name="after">Expected result; findings without a fix keep their markup. Null when nothing is fixed.</param>
    /// <param name="options">Target project and configuration.</param>
    public static async Task Fix(string before, string? after, TestOptions? options = null)
    {
        options ??= new TestOptions();
        var test = new Test(options);
        test.TestState.Sources.Add((options.FileName, Normalize(before)));
        test.FixedState.Sources.Add((options.FileName, Normalize(options.OneByOne ?? after ?? before)));
        if (options.OneByOne is not null)
        {
            test.BatchFixedState.Sources.Add((options.FileName, Normalize(after!)));
            test.BatchFixedState.MarkupHandling = MarkupMode.Allow;
        }

        foreach (var (source, index) in options.Extra.Select((s, i) => (s, i)))
        {
            test.TestState.Sources.Add(($"/0/Extra{index}.cs", Normalize(source)));
            test.FixedState.Sources.Add(($"/0/Extra{index}.cs", Normalize(source)));
        }

        test.TestState.AnalyzerConfigFiles.Add(("/.editorconfig", options.EditorConfig));
        if (options.PuthukkonJson is not null)
            test.TestState.AdditionalFiles.Add(("/puthukkon.json", options.PuthukkonJson));
        if (options.Only is not null)
            test.DisabledDiagnostics.AddRange(new TAnalyzer().SupportedDiagnostics.Select(d => d.Id).Where(id => id != options.Only));

        test.ExpectedDiagnostics.AddRange(options.Expected);
        test.FixedState.MarkupHandling = MarkupMode.Allow;
        await test.RunAsync();
    }

    private static string Normalize(string source) => source.Replace("\r\n", "\n");

    private sealed class Test : CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier>
    {
        private readonly TestOptions _options;

        public Test(TestOptions options)
        {
            _options = options;
            ReferenceAssemblies = Targets.For(options.Target);
            CompilerDiagnostics = options.Compiler;
            TestState.OutputKind = options.Output;
            if (options.FileName != "/0/Test0.cs")
                TestBehaviors |= TestBehaviors.SkipGeneratedCodeCheck;
            if (options.Generators)
                TestBehaviors |= TestBehaviors.SkipGeneratedSourcesCheck;
        }

        protected override ParseOptions CreateParseOptions() =>
            ((CSharpParseOptions)base.CreateParseOptions()).WithLanguageVersion(_options.EffectiveLanguage).WithDocumentationMode(DocumentationMode.Parse);

        protected override CompilationOptions CreateCompilationOptions()
        {
            var options = (CSharpCompilationOptions)base.CreateCompilationOptions();
            return options.WithNullableContextOptions(
                _options.EffectiveLanguage >= LanguageVersion.CSharp8 ? NullableContextOptions.Enable : NullableContextOptions.Disable);
        }

        protected override IEnumerable<System.Type> GetSourceGenerators() =>
            _options.Generators ? MvvmGenerators.Types : [];
    }
}
