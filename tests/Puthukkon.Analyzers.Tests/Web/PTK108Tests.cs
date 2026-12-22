using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK108Tests : HintTests<PTK108_ManualCorsAnalyzer>
{
    protected override string Positive =>
        """
        using Microsoft.AspNetCore.Http;
        class C
        {
            void M(HttpResponse r)
            {
                r.Headers[{|PTK108:"Access-Control-Allow-Origin"|}] = "*";
                r.Headers.Append({|PTK108:"Access-Control-Allow-Origin"|}, "*");
                var x = r.Headers["Access-Control-Allow-Origin"];
            }
        }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.AspNetCore);
}
