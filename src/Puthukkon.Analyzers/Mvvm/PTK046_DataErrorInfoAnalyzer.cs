using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Mvvm;

/// <summary>PTK046: Hand-written INotifyDataErrorInfo → ObservableValidator.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK046_DataErrorInfoAnalyzer() : UsageAnalyzer(Descriptors.PTK046, Usage.Derive("System.ComponentModel.INotifyDataErrorInfo"))
{
    protected override string Note(CompilationCapabilities capabilities) =>
        capabilities.HasType("CommunityToolkit.Mvvm.ComponentModel.ObservableValidator") ? Suffix.None : Suffix.AddPackage("CommunityToolkit.Mvvm");
}
