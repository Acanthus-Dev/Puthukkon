using System.Threading.Tasks;
using Puthukkon.Analyzers.Async;

namespace Puthukkon.Analyzers.Tests.Async;

public class PTK015Tests : HintTests<PTK015_ContinueWithAnalyzer>
{
    protected override string Positive =>
        """
        using System.Threading.Tasks;
        class C { Task M(Task<int> a) => a.ContinueWith(t => t.Result).{|PTK015:ContinueWith|}(t => t.Result + 1); }
        """;

    [Fact]
    public Task Other_methods_with_the_name() => Check(
        """
        using System;
        class C { C ContinueWith(Action a) => this; void M() => ContinueWith(() => { }); }
        """);
}
