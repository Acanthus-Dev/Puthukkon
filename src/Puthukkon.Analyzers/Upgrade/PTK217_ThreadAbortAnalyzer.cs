using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK217: Thread.Abort → cancellation tokens.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK217_ThreadAbortAnalyzer() : UsageAnalyzer(Descriptors.PTK217, Usage.Call("System.Threading.Thread", "Abort", "ResetAbort"))
{
    protected override bool SkipObsolete => true;
}
