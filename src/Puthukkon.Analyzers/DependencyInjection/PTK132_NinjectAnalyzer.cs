using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.DependencyInjection;

/// <summary>PTK132: Ninject bindings → Microsoft.Extensions.DependencyInjection.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK132_NinjectAnalyzer() : UsageAnalyzer(Descriptors.PTK132, Usage.New("Ninject.StandardKernel"), Usage.Derive("Ninject.Modules.NinjectModule"));
