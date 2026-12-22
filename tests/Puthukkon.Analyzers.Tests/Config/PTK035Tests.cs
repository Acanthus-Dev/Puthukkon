using System.Threading.Tasks;
using Puthukkon.Analyzers.Config;

namespace Puthukkon.Analyzers.Tests.Config;

public class PTK035Tests : HintTests<PTK035_SettingsDefaultAnalyzer>
{
    protected override string Positive =>
        """
        class Settings : System.Configuration.ApplicationSettingsBase { public static Settings Default { get; } = new Settings(); public string Url => ""; }
        class Other { public static Other Default { get; } = new Other(); }
        class C { string a = {|PTK035:Settings.Default|}.Url; object b = Other.Default; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Settings);
}
