using System.Threading.Tasks;
using Puthukkon.Analyzers.Config;

namespace Puthukkon.Analyzers.Tests.Config;

public class PTK032Tests : HintTests<PTK032_EnvironmentVariableAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        class C { string M() => {|PTK032:Environment.GetEnvironmentVariable("A")|}; static void Main() => Environment.GetEnvironmentVariable("B"); }
        """;

    [Fact]
    public Task Without_the_configuration_library() => Check(
        """
        using System;
        class C { string M() => Environment.GetEnvironmentVariable("A"); }
        """,
        new() { Target = Target.Net80 });
}
