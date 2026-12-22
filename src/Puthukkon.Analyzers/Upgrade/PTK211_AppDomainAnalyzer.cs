using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK211: AppDomain.CreateDomain → AssemblyLoadContext or a separate process.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK211_AppDomainAnalyzer() : UsageAnalyzer(Descriptors.PTK211, Usage.Call("System.AppDomain", "CreateDomain"))
{
    protected override bool SkipObsolete => true;
}
