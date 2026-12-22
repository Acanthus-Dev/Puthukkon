using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK110: Session["key"] → ASP.NET Core session / distributed cache.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK110_SessionStateAnalyzer() : UsageAnalyzer(
    Descriptors.PTK110, Usage.Member("System.Web.SessionState.HttpSessionState", "this[]"), Usage.Member("System.Web.HttpSessionStateBase", "this[]"));
