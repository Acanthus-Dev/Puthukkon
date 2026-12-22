using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK154Tests : HintTests<PTK154_NoTrackingAnalyzer>
{
    protected override string Positive =>
        """
        using System.Linq;
        using Microsoft.EntityFrameworkCore;
        class C
        {
            object GetPorts(PortContext c) => {|PTK154:c.Ports.Where(p => p.IsOpen).ToListAsync()|};
            object GetNames(PortContext c) => c.Ports.Select(p => p.Name).ToList();
            object GetFast(PortContext c) => c.Ports.AsNoTracking().ToList();
            object Prepare(PortContext c) => c.Ports.ToList();
        }
        class Writer { object GetPorts(PortContext c) { var x = c.Ports.ToList(); c.SaveChanges(); return x; } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EFCore);
}
