using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Logging;

/// <summary>PTK074: Static Serilog Log in libraries → ILogger&lt;T&gt;.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK074_StaticSerilogAnalyzer() : UsageAnalyzer(Descriptors.PTK074, Usage.Call("Serilog.Log", "Verbose", "Debug", "Information", "Warning", "Error", "Fatal", "Write", "ForContext"))
{
    protected override bool AppliesTo(CompilationCapabilities capabilities) => capabilities.Compilation.Options.OutputKind == OutputKind.DynamicallyLinkedLibrary;
}
