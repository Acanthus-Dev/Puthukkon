using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK065: Parameters.AddWithValue → typed parameters.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK065_AddWithValueAnalyzer() : UsageAnalyzer(
    Descriptors.PTK065, Usage.Call("System.Data.SqlClient.SqlParameterCollection", "AddWithValue"), Usage.Call("Microsoft.Data.SqlClient.SqlParameterCollection", "AddWithValue"));
