using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Concurrency;

/// <summary>PTK085: ManualResetEvent / AutoResetEvent in async code → SemaphoreSlim / TaskCompletionSource.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK085_WaitHandleAnalyzer() : UsageAnalyzer(
    Descriptors.PTK085, Usage.Call("System.Threading.WaitHandle", "WaitOne", "WaitAny", "WaitAll"), Usage.Call("System.Threading.ManualResetEventSlim", "Wait"))
{
    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) => AsyncContext.IsInAsyncFunction(operation.Syntax);
}
