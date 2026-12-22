using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK105: Global.asax setup → Program.cs.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK105_GlobalAsaxAnalyzer() : UsageAnalyzer(Descriptors.PTK105, Usage.Derive("System.Web.HttpApplication"));
