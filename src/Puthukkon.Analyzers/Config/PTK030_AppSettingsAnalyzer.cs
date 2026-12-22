using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Config;

/// <summary>PTK030: <c>ConfigurationManager.AppSettings[...]</c> → Options pattern.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK030_AppSettingsAnalyzer() : ConfigurationManagerAnalyzer(Descriptors.PTK030, "AppSettings");
