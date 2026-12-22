using System.Threading.Tasks;
using Puthukkon.Analyzers.DependencyInjection;

namespace Puthukkon.Analyzers.Tests.DependencyInjection;

public class PTK132Tests : HintTests<PTK132_NinjectAnalyzer>
{
    protected override string Positive =>
        """
        class {|PTK132:Bindings|} : Ninject.Modules.NinjectModule { public override void Load() { } }
        class C { object k = {|PTK132:new Ninject.StandardKernel()|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Containers);
}
