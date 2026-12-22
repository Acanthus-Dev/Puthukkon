using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK099Tests : HintTests<PTK099_RandomKeyAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        class Row { public Guid Id { get; set; } = {|PTK099:Guid.NewGuid()|}; public Guid Token { get; set; } = Guid.NewGuid(); }
        class C { Row M() => new Row { Id = {|PTK099:Guid.NewGuid()|} }; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EFCore);
}
