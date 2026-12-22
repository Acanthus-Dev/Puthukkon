using System.Threading.Tasks;
using Puthukkon.Analyzers.DependencyInjection;

namespace Puthukkon.Analyzers.Tests.DependencyInjection;

public class PTK133Tests : HintTests<PTK133_ServiceLocatorAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        using Microsoft.Extensions.DependencyInjection;
        using Unity;
        class C
        {
            private readonly IServiceProvider _provider;
            static IUnityContainer Container { get; set; }
            void M() { {|PTK133:_provider.GetRequiredService<C>()|}; {|PTK133:Container.Resolve<C>()|}; {|PTK133:_provider.GetService(typeof(C))|}; }
        }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Containers);

    [Fact]
    public Task Composition_and_scopes() => Check(
        """
        using System;
        using Microsoft.Extensions.DependencyInjection;
        class C
        {
            private readonly IServiceProvider _provider;
            void M(IServiceProvider p, IServiceScope scope, IServiceCollection s)
            {
                p.GetRequiredService<C>();
                scope.ServiceProvider.GetRequiredService<C>();
                s.AddSingleton(x => _provider.GetRequiredService<C>());
            }
        }
        class PortFactory { private readonly IServiceProvider _provider; object M() => _provider.GetRequiredService<C>(); }
        """,
        Stubs.With(Stubs.Containers));
}
