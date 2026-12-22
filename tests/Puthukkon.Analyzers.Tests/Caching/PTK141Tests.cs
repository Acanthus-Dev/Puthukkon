using System.Threading.Tasks;
using Puthukkon.Analyzers.Caching;

namespace Puthukkon.Analyzers.Tests.Caching;

public class PTK141Tests : HintTests<PTK141_HttpRuntimeCacheAnalyzer>
{
    protected override string Positive =>
        """
        using System.Web;
        class C { object a = {|PTK141:HttpRuntime.Cache|}["a"]; object M(HttpContext c, HttpContextBase b) => {|PTK141:c.Cache|} ?? {|PTK141:b.Cache|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.SystemWeb);
}
