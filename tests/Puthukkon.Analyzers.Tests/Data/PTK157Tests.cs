using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK157Tests : HintTests<PTK157_BulkChangeAnalyzer>
{
    protected override string Positive =>
        """
        using System.Linq;
        class C
        {
            void M(PortContext c, string n)
            {
                {|PTK157:foreach|} (var p in c.Ports.Where(p => p.IsOpen)) { p.Name = n; p.IsOpen = false; }
                var old = c.Ports.ToList();
                {|PTK157:foreach|} (var p in old) c.Ports.Remove(p);
                foreach (var p in old) p.Name = Next(p);
                foreach (var p in new Port[0]) p.Name = n;
                c.SaveChanges();
            }
            string Next(Port p) => "";
            void NotSaved(PortContext c) { foreach (var p in c.Ports) p.Name = ""; }
        }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EFCore);
}
