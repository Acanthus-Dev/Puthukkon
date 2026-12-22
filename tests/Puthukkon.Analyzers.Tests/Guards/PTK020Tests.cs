using System.Threading.Tasks;
using Puthukkon.Analyzers.Guards;
using Puthukkon.CodeFixes.Guards;

namespace Puthukkon.Analyzers.Tests.Guards;

public class PTK020Tests : RuleTests<PTK020_NullGuardAnalyzer, PTK020_NullGuardCodeFix>
{
    protected override string Positive => """
        using System;
        class C
        {
            void M(string port)
            {
                {|PTK020:if (port == null)|}
                    throw new ArgumentNullException(nameof(port));
            }
        }
        """;

    [Fact]
    public Task Fixes_all_if_shapes() => Fix(
        """
        using System;
        class C
        {
            void M(string a, object b, C c, string d, Uri e)
            {
                {|PTK020:if (a == null)|} throw new ArgumentNullException(nameof(a));
                {|PTK020:if (null == b)|}
                {
                    throw new ArgumentNullException("b");
                }

                {|PTK020:if (c is null)|} { throw new ArgumentNullException(paramName: nameof(c)); }
                {|PTK020:if ((object)d == null)|} throw new System.ArgumentNullException(nameof(d));
                {|PTK020:if (ReferenceEquals(d, null))|} throw new ArgumentNullException(nameof(d));
                Console.WriteLine(a);
            }
        }
        """,
        """
        using System;
        class C
        {
            void M(string a, object b, C c, string d, Uri e)
            {
                ArgumentNullException.ThrowIfNull(a);
                ArgumentNullException.ThrowIfNull(b);

                ArgumentNullException.ThrowIfNull(c);
                ArgumentNullException.ThrowIfNull(d);
                ArgumentNullException.ThrowIfNull(d);
                Console.WriteLine(a);
            }
        }
        """);

    [Fact]
    public Task Splits_coalesce_throw() => Fix(
        """
        using System;
        class C
        {
            private readonly string _a;
            private readonly string _b;
            public C(string a, string b)
            {
                // keep a
                _a = {|PTK020:a ?? throw new ArgumentNullException(nameof(a))|}; // tail
                this._b = {|PTK020:b ?? throw new ArgumentNullException(nameof(b))|};
                var c = {|PTK020:a ?? throw new ArgumentNullException(nameof(a))|};
            }
        }
        """,
        """
        using System;
        class C
        {
            private readonly string _a;
            private readonly string _b;
            public C(string a, string b)
            {
                // keep a
                ArgumentNullException.ThrowIfNull(a);
                _a = a; // tail
                ArgumentNullException.ThrowIfNull(b);
                this._b = b;
                ArgumentNullException.ThrowIfNull(a);
                var c = a;
            }
        }
        """);

    [Fact]
    public Task Keeps_comments_and_qualifies_when_System_is_not_imported() => Fix(
        """
        class C
        {
            void M(string port)
            {
                // before
                {|PTK020:if (port == null)|} // same line
                {
                    // inside
                    throw new System.ArgumentNullException(nameof(port));
                } // after
            }
        }
        """,
        """
        class C
        {
            void M(string port)
            {
                // before
                // same line
                // inside
                System.ArgumentNullException.ThrowIfNull(port); // after
            }
        }
        """);

    [Fact]
    public Task Passes_the_parameter_name_when_it_differs() => Fix(
        """
        using System;
        class Options { public string? Name { get; set; } }
        class C
        {
            void M(Options options)
            {
                {|PTK020:if (options.Name == null)|} throw new ArgumentNullException(nameof(options));
            }
        }
        """,
        """
        using System;
        class Options { public string? Name { get; set; } }
        class C
        {
            void M(Options options)
            {
                ArgumentNullException.ThrowIfNull(options.Name, nameof(options));
            }
        }
        """);

    [Fact]
    public Task Ignores_look_alikes() => Check("""
        using System;
        class Money { public static bool operator ==(Money? a, Money? b) => true; public static bool operator !=(Money? a, Money? b) => false; }
        class C
        {
            private readonly string _s;
            C(string s) => _s = s ?? throw new ArgumentNullException(nameof(s));
            void M<T>(string s, int? n, T t, Money m)
            {
                if (s != null) throw new ArgumentNullException(nameof(s));
                if (n == null) throw new ArgumentNullException(nameof(n));
                if (t == null) throw new ArgumentNullException(nameof(t));
                if (m == null) throw new ArgumentNullException(nameof(m));
                if (s == null) throw new InvalidOperationException(nameof(s));
                if (s == null) throw new ArgumentNullException();
                if (s == null) throw new ArgumentNullException(nameof(s)); else Console.WriteLine();
                if (s == null) { Console.WriteLine(); throw new ArgumentNullException(nameof(s)); }
                if (s == null)
                {
        #if DEBUG
                    throw new ArgumentNullException(nameof(s));
        #endif
                }
                M2(s ?? throw new ArgumentNullException(nameof(s)));
            }
            void M2(string s) { }
        }
        """);

    private const string CustomMessage = """
        using System;
        class C
        {
            void M(string port)
            {
                {|PTK020:if (port == null)|} throw new ArgumentNullException(nameof(port), "Port is required");
            }
        }
        """;

    [Fact]
    public Task Custom_message_is_a_hint_in_standard_mode() => Check(CustomMessage);

    [Fact]
    public Task Custom_message_is_fixed_in_aggressive_mode() => Fix(
        CustomMessage,
        """
        using System;
        class C
        {
            void M(string port)
            {
                ArgumentNullException.ThrowIfNull(port);
            }
        }
        """,
        Aggressive);

    [Fact]
    public Task Silent_when_helper_is_missing() => Check(
        """
        using System;
        class C
        {
            void M(string port)
            {
                if (port == null) throw new ArgumentNullException(nameof(port));
            }
        }
        """,
        Target.Net472);

    [Fact]
    public Task Attribute_generated_code_is_not_flagged() => Check("""
        using System;
        [System.CodeDom.Compiler.GeneratedCode("x", "1")]
        class C
        {
            void M(string port)
            {
                if (port == null) throw new ArgumentNullException(nameof(port));
            }
        }
        """);
}
