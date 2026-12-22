using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Http;

/// <summary>PTK006: ServicePointManager settings → SocketsHttpHandler / OS defaults.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK006_ServicePointManagerAnalyzer() : UsageAnalyzer(Descriptors.PTK006, Usage.Member("System.Net.ServicePointManager"))
{
    protected override bool SkipObsolete => true;
}
