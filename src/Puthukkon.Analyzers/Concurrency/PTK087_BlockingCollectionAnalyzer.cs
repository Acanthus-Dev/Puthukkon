using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Concurrency;

/// <summary>PTK087: BlockingCollection → Channel&lt;T&gt;.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK087_BlockingCollectionAnalyzer() : UsageAnalyzer(Descriptors.PTK087, Usage.New("System.Collections.Concurrent.BlockingCollection`1"))
{
    protected override string Note(CompilationCapabilities capabilities) =>
        capabilities.HasType("System.Threading.Channels.Channel`1") ? Suffix.None : Suffix.AddPackage("System.Threading.Channels");
}
