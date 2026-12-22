using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK111: Server.MapPath / HostingEnvironment.MapPath → IWebHostEnvironment.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK111_MapPathAnalyzer() : UsageAnalyzer(
    Descriptors.PTK111, Usage.Call("System.Web.HttpServerUtility", "MapPath"), Usage.Call("System.Web.HttpServerUtilityBase", "MapPath"), Usage.Call("System.Web.Hosting.HostingEnvironment", "MapPath"));
