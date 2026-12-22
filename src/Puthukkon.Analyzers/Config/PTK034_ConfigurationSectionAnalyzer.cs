using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Config;

/// <summary>PTK034: Custom ConfigurationSection → options binding.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK034_ConfigurationSectionAnalyzer() : UsageAnalyzer(
    Descriptors.PTK034, Usage.Derive("System.Configuration.ConfigurationSection"), Usage.Derive("System.Configuration.IConfigurationSectionHandler"));
