using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK063: Synchronous ADO.NET calls in async methods → async overloads.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK063_SyncAdoNetAnalyzer() : AsyncCounterpartAnalyzer(
    Descriptors.PTK063,
    ["System.Data.Common.DbConnection", "System.Data.Common.DbCommand", "System.Data.Common.DbDataReader", "System.Data.Common.DbTransaction"],
    "System.Data.DataTableReader")
{
    /// <inheritdoc />
    protected override bool IsBlocking(IMethodSymbol method) =>
        method.Name is "Open" or "ExecuteReader" or "ExecuteNonQuery" or "ExecuteScalar" or "ExecuteXmlReader" or "Read" or "NextResult" or "Commit" or "Rollback" or "Prepare";
}
