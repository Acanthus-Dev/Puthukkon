using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;
using Puthukkon.CodeFixes.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK156Tests : RuleTests<PTK156_ExecuteSqlCommandAnalyzer, PTK156_ExecuteSqlCommandCodeFix>
{
    protected override string Positive =>
        """
        using Microsoft.EntityFrameworkCore;
        class C { void M(PortContext c) => c.Database.{|PTK156:ExecuteSqlCommand|}("DELETE"); }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EFCore);

    [Fact]
    public Task Uses_the_new_names() => Fix(
        """
        using Microsoft.EntityFrameworkCore;
        class C { void M(PortContext c, int id) { c.Database.{|PTK156:ExecuteSqlCommand|}("DELETE {0}", id); c.Database.{|PTK156:ExecuteSqlCommand|}($"DELETE {id}"); } }
        """,
        """
        using Microsoft.EntityFrameworkCore;
        class C { void M(PortContext c, int id) { c.Database.ExecuteSqlRaw("DELETE {0}", id); c.Database.ExecuteSqlInterpolated($"DELETE {id}"); } }
        """,
        Stubs.With(Stubs.EFCore));

    [Fact]
    public Task EF6_gets_a_hint() => Check(
        """
        class C { void M(System.Data.Entity.DbContext c) => c.Database.{|PTK156:ExecuteSqlCommand|}("DELETE"); }
        """,
        Stubs.With(Stubs.EF6));
}
