using System.Threading.Tasks;
using Puthukkon.Analyzers.Performance;
using Puthukkon.CodeFixes.Performance;

namespace Puthukkon.Analyzers.Tests.Performance;

public class PTK177Tests : RuleTests<PTK177_SortForOneAnalyzer, PTK177_SortForOneCodeFix>
{
    protected override string Positive =>
        """
        using System.Linq;
        class C { int M(int[] a) => {|PTK177:a.OrderBy(x => x).First()|}; }
        """;

    [Fact]
    public Task Uses_the_direct_operator() => Fix(
        """
        using System.Collections.Generic;
        using System.Linq;
        class C
        {
            void M(int[] a, List<string> s, IQueryable<string> q)
            {
                var x = {|PTK177:a.OrderByDescending(i => i).First()|}; // max
                var y = {|PTK177:s.Where(t => t != "").OrderBy(t => t.Length).FirstOrDefault()|};
                var z = {|PTK177:s.GroupBy(t => t.Length).Select(g => g.First())|}.ToList();
                var n1 = {|PTK177:s.OrderBy(t => t).FirstOrDefault()|};
                var n2 = {|PTK177:s.OrderBy(t => t.Length).First()|};
                var n3 = {|PTK177:a.OrderBy(i => i).FirstOrDefault()|};
                var ok = q.OrderBy(t => t.Length).FirstOrDefault() + s.OrderBy(t => t.Length).ThenBy(t => t).First() + s.OrderBy(t => t.Length).First(t => t != "");
            }
        }
        """,
        """
        using System.Collections.Generic;
        using System.Linq;
        class C
        {
            void M(int[] a, List<string> s, IQueryable<string> q)
            {
                var x = a.MaxBy(i => i); // max
                var y = s.Where(t => t != "").MinBy(t => t.Length);
                var z = s.DistinctBy(t => t.Length).ToList();
                var n1 = {|PTK177:s.OrderBy(t => t).FirstOrDefault()|};
                var n2 = {|PTK177:s.OrderBy(t => t.Length).First()|};
                var n3 = {|PTK177:a.OrderBy(i => i).FirstOrDefault()|};
                var ok = q.OrderBy(t => t.Length).FirstOrDefault() + s.OrderBy(t => t.Length).ThenBy(t => t).First() + s.OrderBy(t => t.Length).First(t => t != "");
            }
        }
        """);
}
