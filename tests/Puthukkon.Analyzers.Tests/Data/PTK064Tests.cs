using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK064Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System.Data;
        using System.Threading.Tasks;
        public class C { public DataTable {|PTK064:A|}() => null; public Task<DataSet> {|PTK064:B|}() => null; DataTable Own() => null; public int N(DataTable t) => 1; }
        """;
}
