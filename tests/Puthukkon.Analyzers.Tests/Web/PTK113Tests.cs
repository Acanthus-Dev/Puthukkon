using System.Threading.Tasks;
using Puthukkon.Analyzers.Web;

namespace Puthukkon.Analyzers.Tests.Web;

public class PTK113Tests : HintTests<PTK113_ManualJwtValidationAnalyzer>
{
    protected override string Positive =>
        """
        using Microsoft.AspNetCore.Mvc;
        using System.IdentityModel.Tokens.Jwt;
        class PortsController : ControllerBase { object M(string t) => {|PTK113:new JwtSecurityTokenHandler().ValidateToken(t)|}; }
        class TokenMiddleware { object M(string t) => {|PTK113:new JwtSecurityTokenHandler().ValidateToken(t)|}; }
        class TokenTool { object M(string t) => new JwtSecurityTokenHandler().ValidateToken(t); }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.AspNetCore, Stubs.Jwt);
}
