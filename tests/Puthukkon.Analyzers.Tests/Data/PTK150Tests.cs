using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK150Tests : HintTests<PTK150_EF6ContextAnalyzer>
{
    protected override string Positive =>
        """
        class {|PTK150:Ports|} : System.Data.Entity.DbContext { }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EF6);
}
