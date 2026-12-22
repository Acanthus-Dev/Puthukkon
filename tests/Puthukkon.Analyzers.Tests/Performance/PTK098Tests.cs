using System.Threading.Tasks;
using Puthukkon.Analyzers.Performance;
using Puthukkon.CodeFixes.Performance;

namespace Puthukkon.Analyzers.Tests.Performance;

public class PTK098Tests : RuleTests<PTK098_NewRandomAnalyzer, PTK098_NewRandomCodeFix>
{
    protected override string Positive =>
        """
        class C { int M() => {|PTK098:new System.Random()|}.Next(); }
        """;

    [Fact]
    public Task Shares_the_instance() => Fix(
        """
        using System;
        class C
        {
            static readonly Random R = {|PTK098:new()|}; // shared
            int M() => ({|PTK098:new Random()|}).Next(5) + new Random(5).Next();
        }
        """,
        """
        using System;
        class C
        {
            static readonly Random R = Random.Shared; // shared
            int M() => Random.Shared.Next(5) + new Random(5).Next();
        }
        """);

    // Without a consumer the replacement would not compile.
    [Fact]
    public Task Unused_values_are_left_alone() => Check(
        """
        using System;
        class C { void M() { new Random(); Action a = () => new Random(); } void N() => new Random(); }
        """);
}
