using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.DependencyInjection;

/// <summary>PTK130: Unity container → Microsoft.Extensions.DependencyInjection.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK130_UnityAnalyzer() : UsageAnalyzer(Descriptors.PTK130, Usage.New("Unity.UnityContainer"), Usage.New("Microsoft.Practices.Unity.UnityContainer"));
