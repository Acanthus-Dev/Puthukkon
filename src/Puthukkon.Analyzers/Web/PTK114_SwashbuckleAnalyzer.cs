using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK114: Swashbuckle on .NET 9+ → built-in OpenAPI.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK114_SwashbuckleAnalyzer() : UsageAnalyzer(Descriptors.PTK114, Usage.Call("Microsoft.Extensions.DependencyInjection.SwaggerGenServiceCollectionExtensions", "AddSwaggerGen"))
{
    // The package only exists for .NET 9 and later; this type came with the same version.
    protected override bool AppliesTo(CompilationCapabilities capabilities) => capabilities.HasType("System.Threading.Lock");

    protected override string Note(CompilationCapabilities capabilities) =>
        capabilities.HasType("Microsoft.Extensions.DependencyInjection.OpenApiServiceCollectionExtensions") ? Suffix.None : Suffix.AddPackage("Microsoft.AspNetCore.OpenApi");
}
