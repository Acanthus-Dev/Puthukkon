using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK222: HostingEnvironment.QueueBackgroundWorkItem → BackgroundService.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK222_QueueWorkItemAnalyzer() : UsageAnalyzer(Descriptors.PTK222, Usage.Call("System.Web.Hosting.HostingEnvironment", "QueueBackgroundWorkItem"));
