using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.DependencyInjection;

public class PTK132Tests : TableRuleTests
{
    protected override string Positive =>
        """
        class {|PTK132:Bindings|} : Ninject.Modules.NinjectModule { public override void Load() { } }
        class C { object k = {|PTK132:new Ninject.StandardKernel()|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Containers);
}
