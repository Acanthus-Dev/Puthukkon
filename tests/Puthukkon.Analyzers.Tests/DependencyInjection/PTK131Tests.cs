using System.Threading.Tasks;
using Puthukkon.Analyzers.DependencyInjection;

namespace Puthukkon.Analyzers.Tests.DependencyInjection;

public class PTK131Tests : HintTests<PTK131_AutofacAnalyzer>
{
    protected override string Positive =>
        """
        using Autofac;
        class C { void M() { var b = {|PTK131:new ContainerBuilder()|}; b.RegisterType<C>(); } }
        class D { void M() { var b = new ContainerBuilder(); b.RegisterModule<C>(); } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Containers);
}
