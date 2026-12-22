using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Caching;

/// <summary>PTK140: System.Runtime.Caching.MemoryCache → IMemoryCache.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK140_RuntimeMemoryCacheAnalyzer() : UsageAnalyzer(Descriptors.PTK140, Usage.New("System.Runtime.Caching.MemoryCache"), Usage.Member("System.Runtime.Caching.MemoryCache", "Default"))
{
    protected override string Note(CompilationCapabilities capabilities) =>
        capabilities.HasType("Microsoft.Extensions.Caching.Memory.IMemoryCache") ? Suffix.None : Suffix.AddPackage("Microsoft.Extensions.Caching.Memory");
}
