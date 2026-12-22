using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK113: Manual JWT validation → AddAuthentication().AddJwtBearer().</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK113_ManualJwtValidationAnalyzer() : UsageAnalyzer(
    Descriptors.PTK113,
    Usage.Call("System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler", "ValidateToken", "ValidateTokenAsync"),
    Usage.Call("Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler", "ValidateToken", "ValidateTokenAsync"))
{
    private static readonly string[] RequestTypes =
    [
        "Microsoft.AspNetCore.Mvc.ControllerBase", "Microsoft.AspNetCore.Mvc.Filters.IFilterMetadata", "Microsoft.AspNetCore.Http.IMiddleware",
    ];

    protected override bool AppliesTo(CompilationCapabilities capabilities) => capabilities.HasType(RequestTypes[0]);

    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) =>
        containing.ContainingType is { } type
        && (type.Name.EndsWith("Middleware", StringComparison.Ordinal) || RequestTypes.Any(t => type.IsOrInherits(capabilities.GetType(t))));
}
