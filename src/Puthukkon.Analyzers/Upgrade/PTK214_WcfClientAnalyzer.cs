using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK214: WCF client proxies → dotnet-svcutil proxy or HTTP client.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK214_WcfClientAnalyzer() : UsageAnalyzer(Descriptors.PTK214, Usage.Derive("System.ServiceModel.ClientBase`1"), Usage.New("System.ServiceModel.ChannelFactory`1"));
