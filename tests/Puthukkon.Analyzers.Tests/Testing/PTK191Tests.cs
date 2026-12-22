using System.Threading.Tasks;
using Puthukkon.Analyzers.Testing;
using Puthukkon.CodeFixes.Testing;

namespace Puthukkon.Analyzers.Tests.Testing;

public class PTK191Tests : RuleTests<PTK191_MsTestAssertAnalyzer, PTK191_MsTestAssertCodeFix>
{
    protected override string Positive =>
        """
        using Microsoft.VisualStudio.TestTools.UnitTesting;
        class T { void A() { {|PTK191:Assert.AreEqual(1, 1)|}; } }
        """;

    protected override TestOptions Options => (Stubs.With(Stubs.MsTest, Stubs.Xunit)) with { Config = ["dotnet_diagnostic.PTK191.severity = suggestion"] };

    [Fact]
    public Task Uses_xunit() => Fix(
        """
        using Microsoft.VisualStudio.TestTools.UnitTesting;
        class T
        {
            void A(object o)
            {
                {|PTK191:Assert.AreEqual(1, 1)|}; // same
                {|PTK191:Assert.IsNotNull(o)|};
                {|PTK191:Assert.IsTrue(o == null)|};
            }
        }
        """,
        """
        class T
        {
            void A(object o)
            {
                Xunit.Assert.Equal(1, 1); // same
                Xunit.Assert.NotNull(o);
                Xunit.Assert.True(o == null);
            }
        }
        """,
        (Stubs.With(Stubs.MsTest, Stubs.Xunit)) with { Config = ["dotnet_diagnostic.PTK191.severity = suggestion"] });

    [Fact]
    public Task Messages_stay() => Fix(
        """
        using Microsoft.VisualStudio.TestTools.UnitTesting;
        class T { void A() { {|PTK191:Assert.AreEqual(1, 1, "why")|}; {|PTK191:Assert.AreEqual(1, 1)|}; } }
        """,
        """
        using Microsoft.VisualStudio.TestTools.UnitTesting;
        class T { void A() { {|PTK191:Assert.AreEqual(1, 1, "why")|}; Xunit.Assert.Equal(1, 1); } }
        """,
        (Stubs.With(Stubs.MsTest, Stubs.Xunit)) with { Config = ["dotnet_diagnostic.PTK191.severity = suggestion"] });
}
