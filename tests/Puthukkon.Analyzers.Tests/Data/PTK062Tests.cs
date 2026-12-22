using System.Threading.Tasks;
using Puthukkon.Analyzers.Data;
using Puthukkon.CodeFixes.Data;

namespace Puthukkon.Analyzers.Tests.Data;

public class PTK062Tests : RuleTests<PTK062_SqlClientNamespaceAnalyzer, PTK062_SqlClientNamespaceCodeFix>
{
    protected override string Positive =>
        """
        {|PTK062:using System.Data.SqlClient;|}
        class C { void M(SqlConnection c) { } }
        """;

    [Fact]
    public Task Changes_the_namespace() => Fix(
        """
        using System;
        {|PTK062:using System.Data.SqlClient;|} // sql
        class C { void M(SqlConnection c) { } }
        """,
        """
        using System;
        using Microsoft.Data.SqlClient; // sql
        class C { void M(SqlConnection c) { } }
        """,
        (Stubs.With(Stubs.NewSqlClient)) with { Config = ["puthukkon.mode = aggressive"] });
}
