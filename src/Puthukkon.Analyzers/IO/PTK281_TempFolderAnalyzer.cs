using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.IO;

/// <summary>PTK281: Hand-made temp folders → Directory.CreateTempSubdirectory.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK281_TempFolderAnalyzer() : UsageAnalyzer(Descriptors.PTK281, Usage.Call("System.IO.Path", "Combine", "Join"))
{
    protected override bool AppliesTo(CompilationCapabilities capabilities) => capabilities.HasMember("System.IO.Directory", "CreateTempSubdirectory");

    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities)
    {
        var calls = operation.Descendants().OfType<IInvocationOperation>().Select(i => i.TargetMethod.Name).ToList();
        return calls.Contains("GetTempPath") && (calls.Contains("NewGuid") || calls.Contains("GetRandomFileName"));
    }
}
