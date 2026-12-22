using System.Collections.Immutable;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Tests;

/// <summary>Runs an analyzer directly, for checks on raw diagnostics that the markup cannot express.</summary>
internal static class Analyze
{
    public static async Task<Compilation> CompileAsync(string source, Target target = Target.Net100, LanguageVersion language = LanguageVersion.CSharp14)
    {
        var references = await Targets.For(target).ResolveAsync(LanguageNames.CSharp, default);
        return CSharpCompilation.Create(
            "test",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(language), "Test0.cs")],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }

    public static async Task<ImmutableArray<Diagnostic>> RunAsync(DiagnosticAnalyzer analyzer, string source, Target target = Target.Net100)
    {
        var compilation = await CompileAsync(source, target);
        return await compilation.WithAnalyzers([analyzer]).GetAnalyzerDiagnosticsAsync();
    }
}
