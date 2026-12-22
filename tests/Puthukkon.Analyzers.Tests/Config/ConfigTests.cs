using System.Linq;
using System.Threading.Tasks;
using Puthukkon.Analyzers.Config;

namespace Puthukkon.Analyzers.Tests.Config;

public class PTK030Tests : HintTests<PTK030_AppSettingsAnalyzer>
{
    protected override string Positive => """
        using System.Configuration;
        class C
        {
            int Ttl => int.Parse({|PTK030:ConfigurationManager.AppSettings["CacheTtlSeconds"]|}!);
            string? Get(string key) => {|PTK030:ConfigurationManager.AppSettings.Get("x")|} ?? {|PTK030:ConfigurationManager.AppSettings[key]|};
        }
        """;

    [Fact]
    public Task Works_on_net472() => Check(Positive.Replace("!)", ")").Replace("string?", "string"), Target.Net472);

    [Fact]
    public Task Ignores_look_alikes() => Check("""
        using System.Collections.Specialized;
        using System.Configuration;
        static class Fake { public static NameValueCollection AppSettings { get; } = new(); }
        class C
        {
            string? A => Fake.AppSettings["x"];
            object B => ConfigurationManager.ConnectionStrings["x"];
            int D => ConfigurationManager.AppSettings.Count;
        }
        """);

    [Fact]
    public async Task Key_is_available_to_the_cli()
    {
        var diagnostics = await Analyze.RunAsync(
            new PTK030_AppSettingsAnalyzer(),
            "class C { string? A => System.Configuration.ConfigurationManager.AppSettings[\"Port\"]; }");
        Assert.Equal("Port", Assert.Single(diagnostics).Properties["Key"]);
    }
}

public class PTK031Tests : HintTests<PTK031_ConnectionStringsAnalyzer>
{
    protected override string Positive => """
        using System.Configuration;
        class C { string Cs => {|PTK031:ConfigurationManager.ConnectionStrings["Ports"]|}.ConnectionString; }
        """;

    [Fact]
    public Task Works_on_net472() => Check(Positive, Target.Net472);

    [Fact]
    public Task Ignores_app_settings() => Check("class C { string? A => System.Configuration.ConfigurationManager.AppSettings[\"x\"]; }");
}
