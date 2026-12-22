using System.Threading.Tasks;
using Puthukkon.Analyzers.Config;

namespace Puthukkon.Analyzers.Tests.Config;

public class PTK034Tests : HintTests<PTK034_ConfigurationSectionAnalyzer>
{
    protected override string Positive =>
        """
        using System.Configuration;
        class {|PTK034:Api|} : ConfigurationSection { }
        class {|PTK034:Old|} : IConfigurationSectionHandler { public object Create(object p, object c, System.Xml.XmlNode n) => null; }
        class C { ConfigurationSection x; }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };
}
