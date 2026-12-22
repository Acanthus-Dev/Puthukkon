using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Async;

/// <summary>PTK017: Synchronous I/O in async methods → async overload.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK017_SyncIOAnalyzer() : AsyncCounterpartAnalyzer(
    Descriptors.PTK017,
    ["System.IO.File", "System.IO.Stream", "System.IO.StreamReader", "System.IO.StreamWriter"],
    "System.IO.MemoryStream")
{
    /// <inheritdoc />
    protected override bool IsBlocking(IMethodSymbol method) => method.Name is not ("Dispose" or "Close");
}
