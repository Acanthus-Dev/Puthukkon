using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK066Tests : HintTests<PTK066_ManualRollbackAnalyzer>
{
    protected override string Positive =>
        """
        using System.Data.SqlClient;
        class C { void M(SqlConnection c) { var tx = {|PTK066:c.BeginTransaction()|}; try { tx.Commit(); } catch { tx.Rollback(); throw; } } }
        """;

    [Fact]
    public Task Using_or_no_rollback() => Check(
        """
        using System.Data.SqlClient;
        class C
        {
            void A(SqlConnection c) { using var tx = c.BeginTransaction(); try { tx.Commit(); } catch { tx.Rollback(); throw; } }
            void B(SqlConnection c) { using (var tx = c.BeginTransaction()) { try { tx.Commit(); } catch { tx.Rollback(); throw; } } }
            void D(SqlConnection c) { var tx = c.BeginTransaction(); tx.Commit(); }
            void E(SqlConnection c) { SqlTransaction tx = null; try { tx = {|PTK066:c.BeginTransaction()|}; tx.Commit(); } catch { tx?.Rollback(); throw; } }
        }
        """);
}
