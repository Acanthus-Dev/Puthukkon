using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Logging;

/// <summary>PTK072: log4net → ILogger&lt;T&gt;.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK072_Log4NetAnalyzer() : UsageAnalyzer(Descriptors.PTK072, Usage.Call("log4net.LogManager", "GetLogger"));
