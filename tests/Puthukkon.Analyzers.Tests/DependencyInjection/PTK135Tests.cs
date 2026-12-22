using System.Threading.Tasks;
using Puthukkon.Analyzers.DependencyInjection;
using Puthukkon.CodeFixes.DependencyInjection;

namespace Puthukkon.Analyzers.Tests.DependencyInjection;

public class PTK135Tests : RuleTests<PTK135_GenericGetServiceAnalyzer, PTK135_GenericGetServiceCodeFix>
{
    protected override string Positive =>
        """
        using System;
        class C { object M(IServiceProvider p) => {|PTK135:(C)p.GetService(typeof(C))|}; }
        """;

    [Fact]
    public Task Uses_the_generic_method() => Fix(
        """
        using System;

        class C
        {
            void M(IServiceProvider p)
            {
                var a = {|PTK135:(C)p.GetService(typeof(C))|};
                var b = {|PTK135:p.GetService(typeof(C)) as C|};
                ({|PTK135:(C)p.GetService(typeof(C))|}).M(p); // call
                var c = (object)p.GetService(typeof(C));
            }
        }
        """,
        """
        using System;
        using Microsoft.Extensions.DependencyInjection;

        class C
        {
            void M(IServiceProvider p)
            {
                var a = p.GetService<C>();
                var b = p.GetService<C>();
                p.GetService<C>().M(p); // call
                var c = (object)p.GetService(typeof(C));
            }
        }
        """);

    [Fact]
    public Task Requires_in_aggressive_mode() => Fix(
        """
        using System;
        class C { object M(IServiceProvider p) => {|PTK135:(C)p.GetService(typeof(C))|}; }
        """,
        """
        using System;
        using Microsoft.Extensions.DependencyInjection;
        class C { object M(IServiceProvider p) => p.GetRequiredService<C>(); }
        """,
        new() { Config = ["puthukkon.mode = aggressive"] });
}
