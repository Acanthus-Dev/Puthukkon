using System.Threading.Tasks;
using Puthukkon.Analyzers.Guards;
using Puthukkon.CodeFixes.Guards;

namespace Puthukkon.Analyzers.Tests.Guards;

public class PTK022Tests : RuleTests<PTK022_RangeGuardAnalyzer, PTK022_RangeGuardCodeFix>
{
    protected override string Positive => Wrap("{|PTK022:if (count < 0)|} throw new ArgumentOutOfRangeException(nameof(count));");

    private static string Wrap(string body) => $$"""
        using System;
        class C
        {
            void M(int count, long size, uint u, int max, double d, TimeSpan timeout, DayOfWeek day)
            {
                {{body}}
            }
        }
        """;

    [Theory]
    [InlineData("count < 0", "count", "ThrowIfNegative(count)")]
    [InlineData("0 > count", "count", "ThrowIfNegative(count)")]
    [InlineData("count <= 0", "count", "ThrowIfNegativeOrZero(count)")]
    [InlineData("size == 0", "size", "ThrowIfZero(size)")]
    [InlineData("count != 0", "count", "ThrowIfNotEqual(count, 0)")]
    [InlineData("count > max", "count", "ThrowIfGreaterThan(count, max)")]
    [InlineData("max < count", "count", "ThrowIfGreaterThan(count, max)")]
    [InlineData("size >= 100", "size", "ThrowIfGreaterThanOrEqual(size, 100)")]
    [InlineData("count < 1", "count", "ThrowIfLessThan(count, 1)")]
    [InlineData("count <= max", "count", "ThrowIfLessThanOrEqual(count, max)")]
    [InlineData("count == max", "count", "ThrowIfEqual(count, max)")]
    [InlineData("timeout < TimeSpan.Zero", "timeout", "ThrowIfLessThan(timeout, TimeSpan.Zero)")]
    public Task Fixes_each_comparison(string condition, string name, string call) => Fix(
        Wrap($"{{|PTK022:if ({condition})|}} throw new ArgumentOutOfRangeException(nameof({name}));"),
        Wrap($"ArgumentOutOfRangeException.{call};"));

    [Fact]
    public Task Fix_all_keeps_comments() => Fix(
        Wrap("""
            // sizes
                    {|PTK022:if (count < 0)|} { throw new ArgumentOutOfRangeException(nameof(count)); }
                    {|PTK022:if (max <= 0)|}
                    {
                        // strictly positive
                        throw new ArgumentOutOfRangeException(nameof(max));
                    }
            """),
        Wrap("""
            // sizes
                    ArgumentOutOfRangeException.ThrowIfNegative(count);
                    // strictly positive
                    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(max);
            """));

    [Theory]
    [InlineData("d < 0", "d")] // NaN and -0.0 behave differently
    [InlineData("count < 0 || count > 10", "count")]
    [InlineData("u > 100", "u")] // int literal and uint have no common T
    [InlineData("count > size", "count")]
    [InlineData("day == DayOfWeek.Monday", "day")]
    [InlineData("max < 0", "count")] // different parameter
    public Task Ignores_look_alikes(string condition, string name) =>
        Check(Wrap($"if ({condition}) throw new ArgumentOutOfRangeException(nameof({name}));"));

    [Fact]
    public async Task Custom_message_needs_aggressive_mode()
    {
        var before = Wrap("""{|PTK022:if (count < 0)|} throw new ArgumentOutOfRangeException(nameof(count), count, "must not be negative");""");
        await Check(before);
        await Fix(before, Wrap("ArgumentOutOfRangeException.ThrowIfNegative(count);"), Aggressive);
    }

    [Fact]
    public Task Silent_when_helper_is_missing() => Check(
        "using System; class C { void M(int count) { if (count < 0) throw new ArgumentOutOfRangeException(nameof(count)); } }", Target.Net472);
}
