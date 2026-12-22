using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Config;

/// <summary>PTK031: <c>ConfigurationManager.ConnectionStrings[...]</c> → <c>GetConnectionString</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK031_ConnectionStringsAnalyzer() : ConfigurationManagerAnalyzer(Descriptors.PTK031, "ConnectionStrings");
