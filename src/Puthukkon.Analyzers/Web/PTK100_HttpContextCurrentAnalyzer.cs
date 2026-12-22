using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK100: HttpContext.Current → injected HttpContext / IHttpContextAccessor.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK100_HttpContextCurrentAnalyzer() : UsageAnalyzer(Descriptors.PTK100, Usage.Member("System.Web.HttpContext", "Current"));
