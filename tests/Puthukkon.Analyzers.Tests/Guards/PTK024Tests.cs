using System.Threading.Tasks;
using Puthukkon.Analyzers.Guards;
using Puthukkon.CodeFixes.Guards;

namespace Puthukkon.Analyzers.Tests.Guards;

public class PTK024Tests : RuleTests<PTK024_CodeContractsAnalyzer, PTK024_CodeContractsCodeFix>
{
    protected override string Positive =>
        """
        using System.Diagnostics.Contracts;
        class C { void M(string s) { {|PTK024:Contract.Requires(s != null)|}; } }
        """;

    [Fact]
    public Task Uses_ThrowIfNull() => Fix(
        """
        using System;
        using System.Diagnostics.Contracts;
        class C
        {
            void M(string s, int n)
            {
                {|PTK024:Contract.Requires(s != null)|}; // s
                {|PTK024:Contract.Requires(n > 0)|};
            }
        }
        class D { void M(string s) { {|PTK024:Contract.Requires<ArgumentNullException>(s != null, "s")|}; } }
        """,
        """
        using System;
        using System.Diagnostics.Contracts;
        class C
        {
            void M(string s, int n)
            {
                ArgumentNullException.ThrowIfNull(s); // s
                {|PTK024:Contract.Requires(n > 0)|};
            }
        }
        class D { void M(string s) { ArgumentNullException.ThrowIfNull(s); } }
        """,
        new() { Config = ["puthukkon.mode = aggressive"] });
}
