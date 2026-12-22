using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK151: EF6 Database.SqlQuery&lt;T&gt; → EF Core SqlQuery / FromSql.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK151_EF6SqlQueryAnalyzer() : UsageAnalyzer(Descriptors.PTK151, Usage.Call("System.Data.Entity.Database", "SqlQuery"));
