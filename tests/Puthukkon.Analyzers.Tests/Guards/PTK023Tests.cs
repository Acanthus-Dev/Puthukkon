using System.Threading.Tasks;
using Puthukkon.Analyzers.Guards;
using Puthukkon.CodeFixes.Guards;

namespace Puthukkon.Analyzers.Tests.Guards;

public class PTK023Tests : RuleTests<PTK023_CustomGuardHelperAnalyzer, PTK023_CustomGuardHelperCodeFix>
{
    protected override string Positive =>
        """
        using System;
        static class Guard { public static void NotNull(object value, string name) { if (value == null) throw new ArgumentNullException(name); } }
        class C { void M(string s) { {|PTK023:Guard.NotNull(s, nameof(s))|}; } }
        """;

    [Fact]
    public Task Uses_the_built_in_helpers() => Fix(
        """
        using System;
        static class Guard
        {
            public static void NotNull<T>(T value, string name) where T : class { if (value is null) throw new ArgumentNullException(name); }
            public static void NotEmpty(string value, string name) { if (string.IsNullOrEmpty(value)) { throw new ArgumentException(null, name); } }
            public static void Exact(string value, string name) { if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("text is missing", name); }
        }
        class C
        {
            void M(string s, C c)
            {
                {|PTK023:Guard.NotNull(s, nameof(s))|}; // s
                {|PTK023:Guard.NotNull(s, "other")|};
                Guard.Exact(s, nameof(s));
            }
        }
        """,
        """
        using System;
        static class Guard
        {
            public static void NotNull<T>(T value, string name) where T : class { if (value is null) throw new ArgumentNullException(name); }
            public static void NotEmpty(string value, string name) { if (string.IsNullOrEmpty(value)) { throw new ArgumentException(null, name); } }
            public static void Exact(string value, string name) { if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("text is missing", name); }
        }
        class C
        {
            void M(string s, C c)
            {
                ArgumentNullException.ThrowIfNull(s); // s
                ArgumentNullException.ThrowIfNull(s, "other");
                Guard.Exact(s, nameof(s));
            }
        }
        """);

    [Fact]
    public Task Helpers_that_do_more() => Check(
        """
        using System;
        static class Guard
        {
            public static T NotNull<T>(T value, string name) { if (value == null) throw new ArgumentNullException(name); return value; }
            public static void Logged(object value, string name) { if (value == null) { Console.WriteLine(); throw new ArgumentNullException(name); } }
            public static void Swapped(object value, string name) { if (name == null) throw new ArgumentNullException(name); }
        }
        class C { void M(string s) { Guard.NotNull(s, nameof(s)); Guard.Logged(s, nameof(s)); Guard.Swapped(s, nameof(s)); } }
        """);
}
