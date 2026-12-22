using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;
using Puthukkon.CodeFixes.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK223Tests : RuleTests<PTK223_DelegateBeginInvokeAnalyzer, PTK223_DelegateBeginInvokeCodeFix>
{
    protected override string Positive =>
        """
        using System;
        class C { void M(Action a) { {|PTK223:a.BeginInvoke(null, null)|}; } }
        """;

    [Fact]
    public Task Runs_a_task() => Fix(
        """
        using System;
        class C
        {
            void M(Action<int, string> a, Action b, int n, string s)
            {
                {|PTK223:a.BeginInvoke(5, s, null, null)|}; // go
                {|PTK223:a.BeginInvoke(n, s, null, null)|};
                n++;
                var r = {|PTK223:b.BeginInvoke(null, null)|};
                {|PTK223:b.EndInvoke(r)|};
                {|PTK223:b.BeginInvoke(x => { }, null)|};
            }
        }
        """,
        """
        using System;
        using System.Threading.Tasks;
        class C
        {
            void M(Action<int, string> a, Action b, int n, string s)
            {
                Task.Run(() => a(5, s)); // go
                {|PTK223:a.BeginInvoke(n, s, null, null)|};
                n++;
                var r = {|PTK223:b.BeginInvoke(null, null)|};
                {|PTK223:b.EndInvoke(r)|};
                {|PTK223:b.BeginInvoke(x => { }, null)|};
            }
        }
        """);
}
