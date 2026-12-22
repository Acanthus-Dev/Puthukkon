using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;
using Puthukkon.CodeFixes.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK153Tests : RuleTests<PTK153_StringIncludeAnalyzer, PTK153_StringIncludeCodeFix>
{
    protected override string Positive =>
        """
        using Microsoft.EntityFrameworkCore;
        class C { object M(PortContext c) => c.Ports.Include({|PTK153:"Berths"|}); }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EFCore);

    [Fact]
    public Task Uses_a_lambda() => Fix(
        """
        using System.Linq;
        using Microsoft.EntityFrameworkCore;
        class C
        {
            IQueryable<Port> A(PortContext c) => c.Ports.Include({|PTK153:"Berths"|}).Include({|PTK153:"Parent.Parent"|});
            object B(PortContext c, int x) => c.Ports.Where(p => p.Id == x).Include({|PTK153:nameof(Port.Parent)|});
            void D(PortContext c) { var q = c.Ports.Include({|PTK153:"Parent"|}); q = q.Where(p => p.IsOpen); }
            object E(PortContext c) => c.Ports.Include({|PTK153:"Berths.Port"|});
            object F(PortContext c, string s) => c.Ports.Include(s).Include("Unknown");
        }
        """,
        """
        using System.Linq;
        using Microsoft.EntityFrameworkCore;
        class C
        {
            IQueryable<Port> A(PortContext c) => c.Ports.Include(x => x.Berths).Include(x => x.Parent.Parent);
            object B(PortContext c, int x) => c.Ports.Where(p => p.Id == x).Include(x2 => x2.Parent);
            void D(PortContext c) { var q = c.Ports.Include({|PTK153:"Parent"|}); q = q.Where(p => p.IsOpen); }
            object E(PortContext c) => c.Ports.Include({|PTK153:"Berths.Port"|});
            object F(PortContext c, string s) => c.Ports.Include(s).Include("Unknown");
        }
        """,
        Stubs.With(Stubs.EFCore));
}
