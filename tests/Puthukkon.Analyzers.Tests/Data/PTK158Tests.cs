using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK158Tests : HintTests<PTK158_NewDbContextAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        class C { void M() { using var c = {|PTK158:new PortContext()|}; Func<PortContext> f = () => new PortContext(); } }
        class PortContextFactory { PortContext M() => new PortContext(); }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EFCore);
}
