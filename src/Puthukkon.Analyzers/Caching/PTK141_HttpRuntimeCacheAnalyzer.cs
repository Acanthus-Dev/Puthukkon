using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Caching;

/// <summary>PTK141: HttpRuntime.Cache / HttpContext.Cache → IMemoryCache.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK141_HttpRuntimeCacheAnalyzer() : UsageAnalyzer(
    Descriptors.PTK141, Usage.Member("System.Web.HttpRuntime", "Cache"), Usage.Member("System.Web.HttpContext", "Cache"), Usage.Member("System.Web.HttpContextBase", "Cache"))
{
    protected override string Note(CompilationCapabilities capabilities) =>
        capabilities.HasType("Microsoft.Extensions.Caching.Memory.IMemoryCache") ? Suffix.None : Suffix.AddPackage("Microsoft.Extensions.Caching.Memory");
}
