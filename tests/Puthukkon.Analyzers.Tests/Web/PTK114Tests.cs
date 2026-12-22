using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK114Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using Microsoft.Extensions.DependencyInjection;
        class C { void M(IServiceCollection s) => {|PTK114:s.AddSwaggerGen()|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Swagger);
}
