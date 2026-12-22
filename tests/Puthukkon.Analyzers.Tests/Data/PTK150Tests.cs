using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK150Tests : TableRuleTests
{
    protected override string Positive =>
        """
        class {|PTK150:Ports|} : System.Data.Entity.DbContext { }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EF6);
}
