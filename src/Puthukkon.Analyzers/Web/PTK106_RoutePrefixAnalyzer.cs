using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK106: [RoutePrefix] → [Route] on the controller.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK106_RoutePrefixAnalyzer() : UsageAnalyzer(Descriptors.PTK106, Usage.Attribute("System.Web.Http.RoutePrefixAttribute"), Usage.Attribute("System.Web.Mvc.RoutePrefixAttribute"));
