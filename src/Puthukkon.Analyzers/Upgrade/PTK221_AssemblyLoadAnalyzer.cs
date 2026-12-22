using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK221: Assembly.LoadFrom → AssemblyLoadContext.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK221_AssemblyLoadAnalyzer() : UsageAnalyzer(Descriptors.PTK221, Usage.Call("System.Reflection.Assembly", "LoadFrom", "LoadFile", "UnsafeLoadFrom", "LoadWithPartialName"));
