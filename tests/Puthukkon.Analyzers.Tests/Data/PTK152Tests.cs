using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;
using Puthukkon.CodeFixes.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK152Tests : RuleTests<PTK152_EarlyToListAnalyzer, PTK152_EarlyToListCodeFix>
{
    protected override string Positive =>
        """
        using System.Linq;
        class C { int M(PortContext c) => c.Ports.{|PTK152:ToList()|}.Count(p => p.IsOpen); }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EFCore);

    [Fact]
    public Task Moves_the_condition_into_the_query() => Fix(
        """
        using System.Collections.Generic;
        using System.Linq;
        class C
        {
            int A(PortContext c) => c.Ports.{|PTK152:ToList()|}.Count(p => p.IsOpen && p.Id > 5);
            List<Port> B(PortContext c, int id) => c.Ports.{|PTK152:ToArray()|}.Where(p => p.Id == id).Take(5).ToList();
            IEnumerable<Port> D(PortContext c) => c.Ports.{|PTK152:ToList()|}.Where(p => p.IsOpen);
            int E(PortContext c) => c.Ports.{|PTK152:ToList()|}.Count(p => Check(p));
            object F(PortContext c) { var x = c.Ports.{|PTK152:ToList()|}.Where(p => p.IsOpen); return x; }
            object G(PortContext c) => c.Ports.{|PTK152:ToList()|}.Where(p => p.IsOpen).Select(p => Check(p)).ToList();
            static bool Check(Port p) => true;
            int Memory(List<Port> l) => l.ToList().Count(p => p.IsOpen);
        }
        """,
        """
        using System.Collections.Generic;
        using System.Linq;
        class C
        {
            int A(PortContext c) => c.Ports.Count(p => p.IsOpen && p.Id > 5);
            List<Port> B(PortContext c, int id) => c.Ports.Where(p => p.Id == id).Take(5).ToList();
            IEnumerable<Port> D(PortContext c) => c.Ports.Where(p => p.IsOpen);
            int E(PortContext c) => c.Ports.{|PTK152:ToList()|}.Count(p => Check(p));
            object F(PortContext c) { var x = c.Ports.{|PTK152:ToList()|}.Where(p => p.IsOpen); return x; }
            object G(PortContext c) => c.Ports.{|PTK152:ToList()|}.Where(p => p.IsOpen).Select(p => Check(p)).ToList();
            static bool Check(Port p) => true;
            int Memory(List<Port> l) => l.ToList().Count(p => p.IsOpen);
        }
        """,
        (Stubs.With(Stubs.EFCore)) with { Config = ["puthukkon.mode = aggressive"] });
}
