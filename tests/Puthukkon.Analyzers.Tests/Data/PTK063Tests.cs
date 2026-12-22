using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;
using Puthukkon.CodeFixes.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK063Tests : RuleTests<PTK063_SyncAdoNetAnalyzer, PTK063_SyncAdoNetCodeFix>
{
    protected override string Positive =>
        """
        using System.Data.SqlClient;
        using System.Threading.Tasks;
        class C { async Task M(SqlConnection c) { {|PTK063:c.Open()|}; await Task.Yield(); } }
        """;

    [Fact]
    public Task Awaits() => Fix(
        """
        using System.Data.Common;
        using System.Data.SqlClient;
        using System.Threading;
        using System.Threading.Tasks;
        class C
        {
            async Task M(SqlConnection c, SqlCommand q, CancellationToken stop)
            {
                {|PTK063:c.Open()|};
                using var r = {|PTK063:q.ExecuteReader()|};
                while ({|PTK063:r.Read()|}) r.GetInt32(0);
                var n = (int){|PTK063:q.ExecuteScalar()|};
                c.Close();
            }
            void Sync(DbConnection c) => c.Open();
        }
        """,
        """
        using System.Data.Common;
        using System.Data.SqlClient;
        using System.Threading;
        using System.Threading.Tasks;
        class C
        {
            async Task M(SqlConnection c, SqlCommand q, CancellationToken stop)
            {
                await c.OpenAsync(stop);
                using var r = await q.ExecuteReaderAsync(stop);
                while (await r.ReadAsync(stop)) r.GetInt32(0);
                var n = (int)await q.ExecuteScalarAsync(stop);
                c.Close();
            }
            void Sync(DbConnection c) => c.Open();
        }
        """);

    [Fact]
    public Task Works_on_net472() => Fix(
        """
        using System.Data.SqlClient;
        using System.Threading.Tasks;
        class C { async Task M(SqlConnection c) { {|PTK063:c.Open()|}; } }
        """,
        """
        using System.Data.SqlClient;
        using System.Threading.Tasks;
        class C { async Task M(SqlConnection c) { await c.OpenAsync(); } }
        """,
        new() { Target = Target.Net472 });
}
