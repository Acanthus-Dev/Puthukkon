using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Concurrency;

/// <summary>PTK083: Timer in a service → BackgroundService + PeriodicTimer.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK083_TimerServiceAnalyzer() : UsageAnalyzer(Descriptors.PTK083, Usage.New("System.Threading.Timer"), Usage.New("System.Timers.Timer"))
{
    protected override bool AppliesTo(CompilationCapabilities capabilities) =>
        capabilities.HasType("System.Threading.PeriodicTimer") && capabilities.HasType("Microsoft.Extensions.Hosting.BackgroundService");

    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) =>
        ((IObjectCreationOperation)operation).Arguments.ArgumentFor("period") is not { } period
        || !(period.ConstantValue is { HasValue: true, Value: -1 } || period.Unwrapped().ReferencedSymbol()?.Name is "InfiniteTimeSpan" or "Infinite");
}
