using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Logging;

/// <summary>PTK073: NLog loggers → ILogger&lt;T&gt;.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK073_NLogAnalyzer() : UsageAnalyzer(Descriptors.PTK073, Usage.Call("NLog.LogManager", "GetCurrentClassLogger", "GetLogger"));
