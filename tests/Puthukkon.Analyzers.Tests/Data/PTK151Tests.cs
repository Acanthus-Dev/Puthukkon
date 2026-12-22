using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK151Tests : HintTests<PTK151_EF6SqlQueryAnalyzer>
{
    protected override string Positive =>
        """
        class C { object M(System.Data.Entity.DbContext c) => {|PTK151:c.Database.SqlQuery<int>("SELECT 1")|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EF6);
}
