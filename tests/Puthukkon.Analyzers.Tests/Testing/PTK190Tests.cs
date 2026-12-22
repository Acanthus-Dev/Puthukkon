using System.Threading.Tasks;
using Puthukkon.Analyzers.Testing;
using Puthukkon.CodeFixes.Testing;

namespace Puthukkon.Analyzers.Tests.Testing;

public class PTK190Tests : RuleTests<PTK190_ExpectedExceptionAnalyzer, PTK190_ExpectedExceptionCodeFix>
{
    protected override string Positive =>
        """
        using System;
        using Microsoft.VisualStudio.TestTools.UnitTesting;
        class T { [TestMethod, {|PTK190:ExpectedException(typeof(FormatException))|}] public void A() { int.Parse("a"); } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.MsTest);

    [Fact]
    public Task Asserts_the_exception() => Fix(
        """
        using System;
        using System.Threading.Tasks;
        using Microsoft.VisualStudio.TestTools.UnitTesting;
        public class T
        {
            [TestMethod]
            [{|PTK190:ExpectedException(typeof(FormatException))|}]
            public void A()
            {
                var x = "a";
                // bad
                int.Parse(x);
            }

            // async
            [{|PTK190:ExpectedException(typeof(FormatException))|}]
            [TestMethod]
            public async Task B()
            {
                await Task.Yield();
            }

            [TestMethod, {|PTK190:ExpectedException(typeof(FormatException), "why")|}]
            public void D()
            {
                int.Parse("a");
            }
        }
        """,
        """
        using System;
        using System.Threading.Tasks;
        using Microsoft.VisualStudio.TestTools.UnitTesting;
        public class T
        {
            [TestMethod]
            public void A()
            {
                Assert.ThrowsExactly<FormatException>(() =>
                {
                    var x = "a";
                    // bad
                    int.Parse(x);
                });
            }

            // async
            [TestMethod]
            public async Task B()
            {
                await Assert.ThrowsExactlyAsync<FormatException>(async () =>
                {
                    await Task.Yield();
                });
            }

            [TestMethod, {|PTK190:ExpectedException(typeof(FormatException), "why")|}]
            public void D()
            {
                int.Parse("a");
            }
        }
        """,
        Stubs.With(Stubs.MsTest));
}
