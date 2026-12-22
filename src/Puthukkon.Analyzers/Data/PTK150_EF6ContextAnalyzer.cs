using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK150: Entity Framework 6 context → EF Core migration marker.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK150_EF6ContextAnalyzer() : UsageAnalyzer(Descriptors.PTK150, Usage.Derive("System.Data.Entity.DbContext"));
