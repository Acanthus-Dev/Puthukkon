using System.Threading.Tasks;
using Puthukkon.Analyzers.Guards;
using Puthukkon.CodeFixes.Guards;

namespace Puthukkon.Analyzers.Tests.Guards;

public class PTK021Tests : RuleTests<PTK021_EmptyStringGuardAnalyzer, PTK021_EmptyStringGuardCodeFix>
{
    protected override string Positive => Wrap("""{|PTK021:if (string.IsNullOrEmpty(code))|} throw new ArgumentException("Value cannot be null or empty.", nameof(code));""");

    private static string Wrap(string body) => $$"""
        using System;
        class C
        {
            void M(string code, string name)
            {
                {{body}}
            }
        }
        """;

    [Fact]
    public Task Fixes_both_helpers() => Fix(
        """
        using System;
        class C
        {
            void M(string code, string name)
            {
                // code first
                {|PTK021:if (string.IsNullOrEmpty(code))|}
                {
                    throw new ArgumentException("Value cannot be null or empty.", nameof(code));
                }

                {|PTK021:if (String.IsNullOrWhiteSpace(name))|}
                    throw new ArgumentException("Value cannot be null or whitespace.", "name");
            }
        }
        """,
        """
        using System;
        class C
        {
            void M(string code, string name)
            {
                // code first
                ArgumentException.ThrowIfNullOrEmpty(code);

                ArgumentException.ThrowIfNullOrWhiteSpace(name);
            }
        }
        """);

    [Theory]
    [InlineData("""throw new ArgumentException("Give me a code", nameof(code));""")]
    [InlineData("""throw new ArgumentNullException(nameof(code));""")]
    public async Task Behaviour_changes_need_aggressive_mode(string statement)
    {
        var before = Wrap("{|PTK021:if (string.IsNullOrEmpty(code))|} " + statement);
        await Check(before);
        await Fix(before, Wrap("ArgumentException.ThrowIfNullOrEmpty(code);"), Aggressive);
    }

    [Fact]
    public Task Ignores_look_alikes() => Check(Wrap("""
        if (!string.IsNullOrEmpty(code)) throw new ArgumentException("x", nameof(code));
                if (string.IsNullOrEmpty(code)) throw new InvalidOperationException(nameof(code));
                if (string.IsNullOrEmpty(code)) throw new ArgumentException("no parameter name");
                if (string.IsNullOrEmpty(code) || name == "") throw new ArgumentException("x", nameof(code));
                if (string.IsNullOrEmpty(code.Trim())) throw new ArgumentException("x", nameof(code));
        """));

    [Fact]
    public Task Silent_when_helper_is_missing() => Check(
        Wrap("""if (string.IsNullOrEmpty(code)) throw new ArgumentException("x", nameof(code));"""), Target.Net472);
}
