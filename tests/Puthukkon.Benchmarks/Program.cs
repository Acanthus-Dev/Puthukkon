using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.RegularExpressions;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Analyzers;

// "--budget" is the quick check used by CI; anything else goes to BenchmarkDotNet.
if (args is ["--budget"])
    return await Budget.CheckAsync();

BenchmarkSwitcher.FromAssembly(typeof(AnalyzerBenchmarks).Assembly).Run(args);
return 0;

/// <summary>Compile time without and with all rules.</summary>
[MemoryDiagnoser]
public class AnalyzerBenchmarks
{
    private Compilation _compilation = null!;

    [GlobalSetup]
    public void Setup() => _compilation = Input.Create();

    [Benchmark(Baseline = true)]
    public ImmutableArray<Diagnostic> Compile() => Input.Fresh(_compilation).GetDiagnostics();

    [Benchmark]
    public Task<ImmutableArray<Diagnostic>> CompileWithRules() =>
        Input.Fresh(_compilation).WithAnalyzers(Input.Rules).GetAllDiagnosticsAsync();
}

internal static class Input
{
    public static ImmutableArray<DiagnosticAnalyzer> Rules { get; } =
        [.. typeof(PuthukkonAnalyzer).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && t.IsAssignableTo(typeof(DiagnosticAnalyzer)))
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .Select(t => (DiagnosticAnalyzer)Activator.CreateInstance(t)!)];

    /// <summary>The input files, repeated in separate namespaces.</summary>
    public static Compilation Create()
    {
        const int Copies = 4;
        const string Usings = "global using System; global using System.Collections.Generic; global using System.Linq; global using System.Net.Http; global using System.Net.Http.Json; global using System.Threading; global using System.Threading.Tasks;";

        var assembly = typeof(Input).Assembly;
        var sources = assembly.GetManifestResourceNames().Where(n => n.EndsWith(".cs", StringComparison.Ordinal)).Order(StringComparer.Ordinal)
            .Select(n => new StreamReader(assembly.GetManifestResourceStream(n)!).ReadToEnd()).ToList();
        var trees = Enumerable.Range(0, Copies)
            .SelectMany(i => sources.Select(s => Namespaces.Replace(s, $"$1 Copy{i}.$2")))
            .Append(Usings)
            .Select(s => CSharpSyntaxTree.ParseText(s));
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(p => !Path.GetFileName(p).StartsWith("Puthukkon.", StringComparison.Ordinal))
            .Select(p => MetadataReference.CreateFromFile(p));
        return CSharpCompilation.Create("benchmark", trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static readonly Regex Namespaces = new(@"\b(namespace|using) (Puthukkon|Modern10|Clean10)\b", RegexOptions.CultureInvariant);

    /// <summary>A compilation without cached symbols or bound bodies.</summary>
    public static Compilation Fresh(Compilation compilation) => compilation.Clone();
}

/// <summary>Budget from the architecture document: each rule takes at most 2% of the analysis time.</summary>
internal static class Budget
{
    private const double Limit = 0.02;
    private const int Rounds = 15;

    public static async Task<int> CheckAsync()
    {
        var compilation = Input.Create();
        var perRule = Input.Rules.ToDictionary(r => r, _ => new List<double>());
        var totals = new List<double>();
        for (var round = 0; round < Rounds; round++)
        {
            var options = new CompilationWithAnalyzersOptions(new AnalyzerOptions([]), null, concurrentAnalysis: false, logAnalyzerExecutionTime: true);
            var run = Input.Fresh(compilation).WithAnalyzers(Input.Rules, options);
            var watch = Stopwatch.StartNew();
            var result = await run.GetAnalysisResultAsync(CancellationToken.None);
            run.Compilation.GetDiagnostics();
            totals.Add(watch.Elapsed.TotalMilliseconds);
            foreach (var rule in Input.Rules)
                perRule[rule].Add(result.AnalyzerTelemetryInfo[rule].ExecutionTime.TotalMilliseconds);
        }

        // The median ignores warm-up and garbage collections.
        var total = Median(totals);
        var shares = perRule.Select(r => (Rule: r.Key.GetType().Name, Time: Median(r.Value))).OrderByDescending(r => r.Time).ToList();
        if (shares.Sum(s => s.Time) == 0)
            throw new InvalidOperationException("No execution times were measured.");

        Console.WriteLine($"Compile and analyze: {total:0.0} ms, all rules together: {shares.Sum(s => s.Time):0.0} ms ({shares.Sum(s => s.Time) / total:P1})");
        foreach (var (rule, time) in shares)
            Console.WriteLine($"{(time / total > Limit ? "OVER " : "ok   ")}{time / total,7:P2}  {time,7:0.00} ms  {rule}");
        return shares.Any(s => s.Time / total > Limit) ? 1 : 0;
    }

    private static double Median(List<double> values) => values.Order().ElementAt(values.Count / 2);
}
