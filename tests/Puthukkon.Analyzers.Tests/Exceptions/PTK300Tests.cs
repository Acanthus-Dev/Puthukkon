using System.Threading.Tasks;
using Puthukkon.Analyzers.Exceptions;

namespace Puthukkon.Analyzers.Tests.Exceptions;

public class PTK300Tests : HintTests<PTK300_EmptyCatchAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        class C { void M() { try { M(); } {|PTK300:catch|} { } try { M(); } {|PTK300:catch|} (Exception) { } } }
        """;

    [Fact]
    public Task Handled_or_explained() => Check(
        """
        using System;
        class C
        {
            void M()
            {
                try { M(); } catch (FormatException) { }
                try { M(); } catch { /* best effort */ }
                try { M(); } catch (Exception e) when (e.Message == "a") { }
                try { M(); } catch { throw; }
            }
        }
        """);
}
