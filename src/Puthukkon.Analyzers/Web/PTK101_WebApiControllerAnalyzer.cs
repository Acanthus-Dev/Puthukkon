using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK101: Web API 2 ApiController → ControllerBase with [ApiController].</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK101_WebApiControllerAnalyzer() : UsageAnalyzer(Descriptors.PTK101, Usage.Derive("System.Web.Http.ApiController"));
