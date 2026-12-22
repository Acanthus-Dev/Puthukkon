using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Testing;

/// <summary>PTK192: Thread.Sleep / Task.Delay in tests → FakeTimeProvider.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK192_SleepInTestAnalyzer() : UsageAnalyzer(Descriptors.PTK192, Usage.Call("System.Threading.Thread", "Sleep"), Usage.Call("System.Threading.Tasks.Task", "Delay"))
{
    protected override bool AppliesTo(CompilationCapabilities capabilities) => capabilities.HasType("System.TimeProvider");

    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) =>
        containing.GetAttributes().Any(a => a.AttributeClass?.Name is "FactAttribute" or "TheoryAttribute" or "TestMethodAttribute" or "DataTestMethodAttribute" or "TestAttribute" or "TestCaseAttribute");
}
