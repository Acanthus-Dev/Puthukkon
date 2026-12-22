using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK065Tests : HintTests<PTK065_AddWithValueAnalyzer>
{
    protected override string Positive =>
        """
        using System.Data.SqlClient;
        class C { void M(SqlCommand c) { {|PTK065:c.Parameters.AddWithValue("@a", 5)|}; c.Parameters.Add("@b", System.Data.SqlDbType.Int); } }
        """;
}
