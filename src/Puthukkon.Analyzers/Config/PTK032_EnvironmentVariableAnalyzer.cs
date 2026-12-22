using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Config;

/// <summary>PTK032: Environment.GetEnvironmentVariable → IConfiguration.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK032_EnvironmentVariableAnalyzer() : UsageAnalyzer(Descriptors.PTK032, Usage.Call("System.Environment", "GetEnvironmentVariable"))
{
    protected override bool AppliesTo(CompilationCapabilities capabilities) => capabilities.HasType("Microsoft.Extensions.Configuration.IConfiguration");

    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) =>
        containing.Name is not ("Main" or "<Main>$" or "<top-level-statements-entry-point>");
}
