using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK212: .NET Remoting → gRPC or HTTP.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK212_RemotingAnalyzer() : UsageAnalyzer(
    Descriptors.PTK212,
    Usage.Call("System.Runtime.Remoting.RemotingServices"), Usage.Call("System.Runtime.Remoting.RemotingConfiguration"),
    Usage.Call("System.Runtime.Remoting.Channels.ChannelServices"), Usage.Derive("System.MarshalByRefObject"))
{
    protected override bool AppliesTo(CompilationCapabilities capabilities) => capabilities.HasType("System.Runtime.Remoting.RemotingServices");
}
