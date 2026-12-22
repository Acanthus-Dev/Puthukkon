using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK155Tests : HintTests<PTK155_SaveInLoopAnalyzer>
{
    protected override string Positive =>
        """
        class C
        {
            void M(PortContext c, Port[] ports)
            {
                foreach (var p in ports) { c.Ports.Add(p); {|PTK155:c.SaveChanges()|}; }
                for (var i = 0; i < 5; i++) { if (i % 100 == 0) c.SaveChanges(); }
                c.SaveChanges();
            }
        }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EFCore);
}
