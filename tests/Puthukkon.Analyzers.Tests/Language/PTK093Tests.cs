using System.Threading.Tasks;
using Puthukkon.Analyzers.Language;
using Puthukkon.CodeFixes.Language;

namespace Puthukkon.Analyzers.Tests.Language;

public class PTK093Tests : RuleTests<PTK093_StringFormatAnalyzer, PTK093_StringFormatCodeFix>
{
    protected override string Positive =>
        """
        class C { string M(int a) => {|PTK093:string.Format("a {0}", a)|}; }
        """;

    [Fact]
    public Task Interpolates() => Fix(
        """
        using System;
        using System.Globalization;
        class C
        {
            void M(int a, string b, object[] all)
            {
                var x = {|PTK093:string.Format("{0}: {1,5:N2} {{x}} \"q\" {0}\n", b, a)|}; // text
                x = {|PTK093:String.Format(@"c:\{0}", a > 5 ? 1 : 2)|};
                x = {|PTK093:string.Format("{0} {1}", Next(), Next())|};
                x = {|PTK093:string.Format("{1} {0}", Next(), Next())|};
                x = {|PTK093:string.Format("{0}", string.Join(",", b))|};
                x = {|PTK093:string.Format("{0} {1}", all)|};
                x = string.Format(CultureInfo.InvariantCulture, "{0}", a);
                x = string.Format(b, a);
            }
            int Next() => 1;
        }
        """,
        """
        using System;
        using System.Globalization;
        class C
        {
            void M(int a, string b, object[] all)
            {
                var x = $"{b}: {a,5:N2} {{x}} \"q\" {b}\n"; // text
                x = $@"c:\{(a > 5 ? 1 : 2)}";
                x = $"{Next()} {Next()}";
                x = {|PTK093:string.Format("{1} {0}", Next(), Next())|};
                x = {|PTK093:string.Format("{0}", string.Join(",", b))|};
                x = {|PTK093:string.Format("{0} {1}", all)|};
                x = string.Format(CultureInfo.InvariantCulture, "{0}", a);
                x = string.Format(b, a);
            }
            int Next() => 1;
        }
        """);

    // Without a consumer the replacement would not compile.
    [Fact]
    public Task Unused_values_are_left_alone() => Check(
        """
        class C { void M(int a) { string.Format("a {0}", a); } }
        """);
}
