using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK115: Hand-written health check controller → MapHealthChecks.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK115_HealthControllerAnalyzer() : UsageAnalyzer(
    Descriptors.PTK115, Usage.Derive("Microsoft.AspNetCore.Mvc.ControllerBase"), Usage.Derive("Microsoft.AspNetCore.Mvc.Controller"))
{
    protected override bool Accepts(INamedTypeSymbol type, CompilationCapabilities capabilities) =>
        type.Name is "HealthController" or "HealthCheckController" or "HealthChecksController";
}
