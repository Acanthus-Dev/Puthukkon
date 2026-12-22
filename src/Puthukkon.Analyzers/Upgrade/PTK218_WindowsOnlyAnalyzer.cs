using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK218: Windows-only APIs → guard with an OS check.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK218_WindowsOnlyAnalyzer() : UsageAnalyzer(
    Descriptors.PTK218,
    Usage.Member("Microsoft.Win32.Registry"), Usage.Call("Microsoft.Win32.Registry"), Usage.New("System.Diagnostics.EventLog"), Usage.Call("System.Diagnostics.EventLog"),
    Usage.New("System.Management.ManagementObjectSearcher"), Usage.New("System.Management.ManagementClass"))
{
    // Where this method exists, CA1416 does the job.
    protected override bool AppliesTo(CompilationCapabilities capabilities) => !capabilities.HasMember("System.OperatingSystem", "IsWindows");

    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) =>
        !operation.Ancestors().OfType<IConditionalOperation>().Any(c => c.Condition.DescendantsAndSelf().Any(o => o is IInvocationOperation { TargetMethod.Name: "IsOSPlatform" }));
}
