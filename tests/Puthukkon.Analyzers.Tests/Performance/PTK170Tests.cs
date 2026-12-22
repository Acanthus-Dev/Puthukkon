using System.Threading.Tasks;
using Puthukkon.Analyzers.Performance;
using Puthukkon.CodeFixes.Performance;

namespace Puthukkon.Analyzers.Tests.Performance;

public class PTK170Tests : RuleTests<PTK170_StringAppendAnalyzer, PTK170_StringAppendCodeFix>
{
    protected override string Positive =>
        """
        class C { string M(string[] l) { var s = ""; foreach (var x in l) {|PTK170:s += x|}; return s; } }
        """;

    [Fact]
    public Task Uses_a_StringBuilder() => Fix(
        """
        using System;
        class C
        {
            string A(string[] l)
            {
                string s = string.Empty; // text
                for (var i = 0; i < l.Length; i++)
                {
                    {|PTK170:s += l[i] + ","|}; // item
                    {|PTK170:s += i|};
                }
                s += "end";
                Console.WriteLine(s.Length);
                return s;
            }
            string B(string[] l) { var s = "start"; foreach (var x in l) {|PTK170:s += x|}; return s; }
            string D(string[] l) { var s = ""; foreach (var x in l) { if (s.Length > 0) {|PTK170:s += ","|}; {|PTK170:s += x|}; } return s; }
            string F(char[][] l) { var s = ""; foreach (var x in l) {|PTK170:s += x|}; return s; }
            void E(string[] l) { foreach (var x in l) { var s = ""; s += x; } }
        }
        """,
        """
        using System;
        using System.Text;
        class C
        {
            string A(string[] l)
            {
                StringBuilder s = new StringBuilder(); // text
                for (var i = 0; i < l.Length; i++)
                {
                    s.Append(l[i] + ","); // item
                    s.Append(i);
                }
                s.Append("end");
                Console.WriteLine(s.ToString().Length);
                return s.ToString();
            }
            string B(string[] l) { var s = "start"; foreach (var x in l) {|PTK170:s += x|}; return s; }
            string D(string[] l) { var s = ""; foreach (var x in l) { if (s.Length > 0) {|PTK170:s += ","|}; {|PTK170:s += x|}; } return s; }
            string F(char[][] l) { var s = ""; foreach (var x in l) {|PTK170:s += x|}; return s; }
            void E(string[] l) { foreach (var x in l) { var s = ""; s += x; } }
        }
        """);
}
