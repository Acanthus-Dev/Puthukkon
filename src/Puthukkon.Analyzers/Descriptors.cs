using Microsoft.CodeAnalysis;
using Puthukkon.Core;

namespace Puthukkon.Analyzers;

/// <summary>Diagnostic descriptors of all rules. Texts live in <c>Resources.resx</c>.</summary>
public static class Descriptors
{
    private static readonly string[] Tags = ["Puthukkon", "Modernization"];

    public static readonly DiagnosticDescriptor PTK001 = new(
        id: "PTK001",
        title: Text(nameof(Resources.PTK001_Title)),
        messageFormat: Text(nameof(Resources.PTK001_Message)),
        category: Categories.Http,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK001_Description)),
        helpLinkUri: HelpLinks.For("PTK001"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK002 = new(
        id: "PTK002",
        title: Text(nameof(Resources.PTK002_Title)),
        messageFormat: Text(nameof(Resources.PTK002_Message)),
        category: Categories.Http,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK002_Description)),
        helpLinkUri: HelpLinks.For("PTK002"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK003 = new(
        id: "PTK003",
        title: Text(nameof(Resources.PTK003_Title)),
        messageFormat: Text(nameof(Resources.PTK003_Message)),
        category: Categories.Http,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK003_Description)),
        helpLinkUri: HelpLinks.For("PTK003"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK004 = new(
        id: "PTK004",
        title: Text(nameof(Resources.PTK004_Title)),
        messageFormat: Text(nameof(Resources.PTK004_Message)),
        category: Categories.Http,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK004_Description)),
        helpLinkUri: HelpLinks.For("PTK004"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK005 = new(
        id: "PTK005",
        title: Text(nameof(Resources.PTK005_Title)),
        messageFormat: Text(nameof(Resources.PTK005_Message)),
        category: Categories.Http,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK005_Description)),
        helpLinkUri: HelpLinks.For("PTK005"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK009 = new(
        id: "PTK009",
        title: Text(nameof(Resources.PTK009_Title)),
        messageFormat: Text(nameof(Resources.PTK009_Message)),
        category: Categories.Http,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK009_Description)),
        helpLinkUri: HelpLinks.For("PTK009"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK010 = new(
        id: "PTK010",
        title: Text(nameof(Resources.PTK010_Title)),
        messageFormat: Text(nameof(Resources.PTK010_Message)),
        category: Categories.Async,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK010_Description)),
        helpLinkUri: HelpLinks.For("PTK010"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK011 = new(
        id: "PTK011",
        title: Text(nameof(Resources.PTK011_Title)),
        messageFormat: Text(nameof(Resources.PTK011_Message)),
        category: Categories.Async,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK011_Description)),
        helpLinkUri: HelpLinks.For("PTK011"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK012 = new(
        id: "PTK012",
        title: Text(nameof(Resources.PTK012_Title)),
        messageFormat: Text(nameof(Resources.PTK012_Message)),
        category: Categories.Async,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK012_Description)),
        helpLinkUri: HelpLinks.For("PTK012"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK013 = new(
        id: "PTK013",
        title: Text(nameof(Resources.PTK013_Title)),
        messageFormat: Text(nameof(Resources.PTK013_Message)),
        category: Categories.Async,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK013_Description)),
        helpLinkUri: HelpLinks.For("PTK013"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK014 = new(
        id: "PTK014",
        title: Text(nameof(Resources.PTK014_Title)),
        messageFormat: Text(nameof(Resources.PTK014_Message)),
        category: Categories.Async,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK014_Description)),
        helpLinkUri: HelpLinks.For("PTK014"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK015 = new(
        id: "PTK015",
        title: Text(nameof(Resources.PTK015_Title)),
        messageFormat: Text(nameof(Resources.PTK015_Message)),
        category: Categories.Async,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK015_Description)),
        helpLinkUri: HelpLinks.For("PTK015"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK017 = new(
        id: "PTK017",
        title: Text(nameof(Resources.PTK017_Title)),
        messageFormat: Text(nameof(Resources.PTK017_Message)),
        category: Categories.Async,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK017_Description)),
        helpLinkUri: HelpLinks.For("PTK017"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK018 = new(
        id: "PTK018",
        title: Text(nameof(Resources.PTK018_Title)),
        messageFormat: Text(nameof(Resources.PTK018_Message)),
        category: Categories.Async,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK018_Description)),
        helpLinkUri: HelpLinks.For("PTK018"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK020 = new(
        id: "PTK020",
        title: Text(nameof(Resources.PTK020_Title)),
        messageFormat: Text(nameof(Resources.PTK020_Message)),
        category: Categories.Guards,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK020_Description)),
        helpLinkUri: HelpLinks.For("PTK020"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK021 = new(
        id: "PTK021",
        title: Text(nameof(Resources.PTK021_Title)),
        messageFormat: Text(nameof(Resources.PTK021_Message)),
        category: Categories.Guards,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK021_Description)),
        helpLinkUri: HelpLinks.For("PTK021"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK022 = new(
        id: "PTK022",
        title: Text(nameof(Resources.PTK022_Title)),
        messageFormat: Text(nameof(Resources.PTK022_Message)),
        category: Categories.Guards,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK022_Description)),
        helpLinkUri: HelpLinks.For("PTK022"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK023 = new(
        id: "PTK023",
        title: Text(nameof(Resources.PTK023_Title)),
        messageFormat: Text(nameof(Resources.PTK023_Message)),
        category: Categories.Guards,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK023_Description)),
        helpLinkUri: HelpLinks.For("PTK023"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK030 = new(
        id: "PTK030",
        title: Text(nameof(Resources.PTK030_Title)),
        messageFormat: Text(nameof(Resources.PTK030_Message)),
        category: Categories.Config,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK030_Description)),
        helpLinkUri: HelpLinks.For("PTK030"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK031 = new(
        id: "PTK031",
        title: Text(nameof(Resources.PTK031_Title)),
        messageFormat: Text(nameof(Resources.PTK031_Message)),
        category: Categories.Config,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK031_Description)),
        helpLinkUri: HelpLinks.For("PTK031"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK033 = new(
        id: "PTK033",
        title: Text(nameof(Resources.PTK033_Title)),
        messageFormat: Text(nameof(Resources.PTK033_Message)),
        category: Categories.Config,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK033_Description)),
        helpLinkUri: HelpLinks.For("PTK033"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK035 = new(
        id: "PTK035",
        title: Text(nameof(Resources.PTK035_Title)),
        messageFormat: Text(nameof(Resources.PTK035_Message)),
        category: Categories.Config,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK035_Description)),
        helpLinkUri: HelpLinks.For("PTK035"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK040 = new(
        id: "PTK040",
        title: Text(nameof(Resources.PTK040_Title)),
        messageFormat: Text(nameof(Resources.PTK040_Message)),
        category: Categories.Mvvm,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK040_Description)),
        helpLinkUri: HelpLinks.For("PTK040"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK041 = new(
        id: "PTK041",
        title: Text(nameof(Resources.PTK041_Title)),
        messageFormat: Text(nameof(Resources.PTK041_Message)),
        category: Categories.Mvvm,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK041_Description)),
        helpLinkUri: HelpLinks.For("PTK041"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK042 = new(
        id: "PTK042",
        title: Text(nameof(Resources.PTK042_Title)),
        messageFormat: Text(nameof(Resources.PTK042_Message)),
        category: Categories.Mvvm,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK042_Description)),
        helpLinkUri: HelpLinks.For("PTK042"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK043 = new(
        id: "PTK043",
        title: Text(nameof(Resources.PTK043_Title)),
        messageFormat: Text(nameof(Resources.PTK043_Message)),
        category: Categories.Mvvm,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK043_Description)),
        helpLinkUri: HelpLinks.For("PTK043"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK044 = new(
        id: "PTK044",
        title: Text(nameof(Resources.PTK044_Title)),
        messageFormat: Text(nameof(Resources.PTK044_Message)),
        category: Categories.Mvvm,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK044_Description)),
        helpLinkUri: HelpLinks.For("PTK044"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK045 = new(
        id: "PTK045",
        title: Text(nameof(Resources.PTK045_Title)),
        messageFormat: Text(nameof(Resources.PTK045_Message)),
        category: Categories.Mvvm,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK045_Description)),
        helpLinkUri: HelpLinks.For("PTK045"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK046 = new(
        id: "PTK046",
        title: Text(nameof(Resources.PTK046_Title)),
        messageFormat: Text(nameof(Resources.PTK046_Message)),
        category: Categories.Mvvm,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK046_Description)),
        helpLinkUri: HelpLinks.For("PTK046"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK047 = new(
        id: "PTK047",
        title: Text(nameof(Resources.PTK047_Title)),
        messageFormat: Text(nameof(Resources.PTK047_Message)),
        category: Categories.Mvvm,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK047_Description)),
        helpLinkUri: HelpLinks.For("PTK047"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK050 = new(
        id: "PTK050",
        title: Text(nameof(Resources.PTK050_Title)),
        messageFormat: Text(nameof(Resources.PTK050_Message)),
        category: Categories.Json,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK050_Description)),
        helpLinkUri: HelpLinks.For("PTK050"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK060 = new(
        id: "PTK060",
        title: Text(nameof(Resources.PTK060_Title)),
        messageFormat: Text(nameof(Resources.PTK060_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK060_Description)),
        helpLinkUri: HelpLinks.For("PTK060"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK061 = new(
        id: "PTK061",
        title: Text(nameof(Resources.PTK061_Title)),
        messageFormat: Text(nameof(Resources.PTK061_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK061_Description)),
        helpLinkUri: HelpLinks.For("PTK061"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK062 = new(
        id: "PTK062",
        title: Text(nameof(Resources.PTK062_Title)),
        messageFormat: Text(nameof(Resources.PTK062_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK062_Description)),
        helpLinkUri: HelpLinks.For("PTK062"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK063 = new(
        id: "PTK063",
        title: Text(nameof(Resources.PTK063_Title)),
        messageFormat: Text(nameof(Resources.PTK063_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK063_Description)),
        helpLinkUri: HelpLinks.For("PTK063"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK070 = new(
        id: "PTK070",
        title: Text(nameof(Resources.PTK070_Title)),
        messageFormat: Text(nameof(Resources.PTK070_Message)),
        category: Categories.Logging,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK070_Description)),
        helpLinkUri: HelpLinks.For("PTK070"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK071 = new(
        id: "PTK071",
        title: Text(nameof(Resources.PTK071_Title)),
        messageFormat: Text(nameof(Resources.PTK071_Message)),
        category: Categories.Logging,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK071_Description)),
        helpLinkUri: HelpLinks.For("PTK071"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK072 = new(
        id: "PTK072",
        title: Text(nameof(Resources.PTK072_Title)),
        messageFormat: Text(nameof(Resources.PTK072_Message)),
        category: Categories.Logging,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK072_Description)),
        helpLinkUri: HelpLinks.For("PTK072"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK073 = new(
        id: "PTK073",
        title: Text(nameof(Resources.PTK073_Title)),
        messageFormat: Text(nameof(Resources.PTK073_Message)),
        category: Categories.Logging,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK073_Description)),
        helpLinkUri: HelpLinks.For("PTK073"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK080 = new(
        id: "PTK080",
        title: Text(nameof(Resources.PTK080_Title)),
        messageFormat: Text(nameof(Resources.PTK080_Message)),
        category: Categories.Concurrency,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK080_Description)),
        helpLinkUri: HelpLinks.For("PTK080"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK081 = new(
        id: "PTK081",
        title: Text(nameof(Resources.PTK081_Title)),
        messageFormat: Text(nameof(Resources.PTK081_Message)),
        category: Categories.Concurrency,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK081_Description)),
        helpLinkUri: HelpLinks.For("PTK081"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK082 = new(
        id: "PTK082",
        title: Text(nameof(Resources.PTK082_Title)),
        messageFormat: Text(nameof(Resources.PTK082_Message)),
        category: Categories.Concurrency,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK082_Description)),
        helpLinkUri: HelpLinks.For("PTK082"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK083 = new(
        id: "PTK083",
        title: Text(nameof(Resources.PTK083_Title)),
        messageFormat: Text(nameof(Resources.PTK083_Message)),
        category: Categories.Concurrency,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK083_Description)),
        helpLinkUri: HelpLinks.For("PTK083"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK086 = new(
        id: "PTK086",
        title: Text(nameof(Resources.PTK086_Title)),
        messageFormat: Text(nameof(Resources.PTK086_Message)),
        category: Categories.Concurrency,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK086_Description)),
        helpLinkUri: HelpLinks.For("PTK086"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK090 = new(
        id: "PTK090",
        title: Text(nameof(Resources.PTK090_Title)),
        messageFormat: Text(nameof(Resources.PTK090_Message)),
        category: Categories.Language,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK090_Description)),
        helpLinkUri: HelpLinks.For("PTK090"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK091 = new(
        id: "PTK091",
        title: Text(nameof(Resources.PTK091_Title)),
        messageFormat: Text(nameof(Resources.PTK091_Message)),
        category: Categories.Language,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK091_Description)),
        helpLinkUri: HelpLinks.For("PTK091"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK100 = new(
        id: "PTK100",
        title: Text(nameof(Resources.PTK100_Title)),
        messageFormat: Text(nameof(Resources.PTK100_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK100_Description)),
        helpLinkUri: HelpLinks.For("PTK100"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK103 = new(
        id: "PTK103",
        title: Text(nameof(Resources.PTK103_Title)),
        messageFormat: Text(nameof(Resources.PTK103_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK103_Description)),
        helpLinkUri: HelpLinks.For("PTK103"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK104 = new(
        id: "PTK104",
        title: Text(nameof(Resources.PTK104_Title)),
        messageFormat: Text(nameof(Resources.PTK104_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK104_Description)),
        helpLinkUri: HelpLinks.For("PTK104"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK107 = new(
        id: "PTK107",
        title: Text(nameof(Resources.PTK107_Title)),
        messageFormat: Text(nameof(Resources.PTK107_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK107_Description)),
        helpLinkUri: HelpLinks.For("PTK107"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK113 = new(
        id: "PTK113",
        title: Text(nameof(Resources.PTK113_Title)),
        messageFormat: Text(nameof(Resources.PTK113_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK113_Description)),
        helpLinkUri: HelpLinks.For("PTK113"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK115 = new(
        id: "PTK115",
        title: Text(nameof(Resources.PTK115_Title)),
        messageFormat: Text(nameof(Resources.PTK115_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK115_Description)),
        helpLinkUri: HelpLinks.For("PTK115"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK130 = new(
        id: "PTK130",
        title: Text(nameof(Resources.PTK130_Title)),
        messageFormat: Text(nameof(Resources.PTK130_Message)),
        category: Categories.DependencyInjection,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK130_Description)),
        helpLinkUri: HelpLinks.For("PTK130"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK131 = new(
        id: "PTK131",
        title: Text(nameof(Resources.PTK131_Title)),
        messageFormat: Text(nameof(Resources.PTK131_Message)),
        category: Categories.DependencyInjection,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK131_Description)),
        helpLinkUri: HelpLinks.For("PTK131"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK132 = new(
        id: "PTK132",
        title: Text(nameof(Resources.PTK132_Title)),
        messageFormat: Text(nameof(Resources.PTK132_Message)),
        category: Categories.DependencyInjection,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK132_Description)),
        helpLinkUri: HelpLinks.For("PTK132"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK133 = new(
        id: "PTK133",
        title: Text(nameof(Resources.PTK133_Title)),
        messageFormat: Text(nameof(Resources.PTK133_Message)),
        category: Categories.DependencyInjection,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK133_Description)),
        helpLinkUri: HelpLinks.For("PTK133"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK134 = new(
        id: "PTK134",
        title: Text(nameof(Resources.PTK134_Title)),
        messageFormat: Text(nameof(Resources.PTK134_Message)),
        category: Categories.DependencyInjection,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK134_Description)),
        helpLinkUri: HelpLinks.For("PTK134"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK135 = new(
        id: "PTK135",
        title: Text(nameof(Resources.PTK135_Title)),
        messageFormat: Text(nameof(Resources.PTK135_Message)),
        category: Categories.DependencyInjection,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK135_Description)),
        helpLinkUri: HelpLinks.For("PTK135"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK140 = new(
        id: "PTK140",
        title: Text(nameof(Resources.PTK140_Title)),
        messageFormat: Text(nameof(Resources.PTK140_Message)),
        category: Categories.Caching,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK140_Description)),
        helpLinkUri: HelpLinks.For("PTK140"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK141 = new(
        id: "PTK141",
        title: Text(nameof(Resources.PTK141_Title)),
        messageFormat: Text(nameof(Resources.PTK141_Message)),
        category: Categories.Caching,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK141_Description)),
        helpLinkUri: HelpLinks.For("PTK141"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK142 = new(
        id: "PTK142",
        title: Text(nameof(Resources.PTK142_Title)),
        messageFormat: Text(nameof(Resources.PTK142_Message)),
        category: Categories.Caching,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK142_Description)),
        helpLinkUri: HelpLinks.For("PTK142"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK143 = new(
        id: "PTK143",
        title: Text(nameof(Resources.PTK143_Title)),
        messageFormat: Text(nameof(Resources.PTK143_Message)),
        category: Categories.Caching,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK143_Description)),
        helpLinkUri: HelpLinks.For("PTK143"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK144 = new(
        id: "PTK144",
        title: Text(nameof(Resources.PTK144_Title)),
        messageFormat: Text(nameof(Resources.PTK144_Message)),
        category: Categories.Caching,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK144_Description)),
        helpLinkUri: HelpLinks.For("PTK144"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK145 = new(
        id: "PTK145",
        title: Text(nameof(Resources.PTK145_Title)),
        messageFormat: Text(nameof(Resources.PTK145_Message)),
        category: Categories.Caching,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK145_Description)),
        helpLinkUri: HelpLinks.For("PTK145"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK150 = new(
        id: "PTK150",
        title: Text(nameof(Resources.PTK150_Title)),
        messageFormat: Text(nameof(Resources.PTK150_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK150_Description)),
        helpLinkUri: HelpLinks.For("PTK150"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK151 = new(
        id: "PTK151",
        title: Text(nameof(Resources.PTK151_Title)),
        messageFormat: Text(nameof(Resources.PTK151_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK151_Description)),
        helpLinkUri: HelpLinks.For("PTK151"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK152 = new(
        id: "PTK152",
        title: Text(nameof(Resources.PTK152_Title)),
        messageFormat: Text(nameof(Resources.PTK152_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK152_Description)),
        helpLinkUri: HelpLinks.For("PTK152"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK153 = new(
        id: "PTK153",
        title: Text(nameof(Resources.PTK153_Title)),
        messageFormat: Text(nameof(Resources.PTK153_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK153_Description)),
        helpLinkUri: HelpLinks.For("PTK153"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK154 = new(
        id: "PTK154",
        title: Text(nameof(Resources.PTK154_Title)),
        messageFormat: Text(nameof(Resources.PTK154_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK154_Description)),
        helpLinkUri: HelpLinks.For("PTK154"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK155 = new(
        id: "PTK155",
        title: Text(nameof(Resources.PTK155_Title)),
        messageFormat: Text(nameof(Resources.PTK155_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK155_Description)),
        helpLinkUri: HelpLinks.For("PTK155"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK156 = new(
        id: "PTK156",
        title: Text(nameof(Resources.PTK156_Title)),
        messageFormat: Text(nameof(Resources.PTK156_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK156_Description)),
        helpLinkUri: HelpLinks.For("PTK156"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK157 = new(
        id: "PTK157",
        title: Text(nameof(Resources.PTK157_Title)),
        messageFormat: Text(nameof(Resources.PTK157_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK157_Description)),
        helpLinkUri: HelpLinks.For("PTK157"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK158 = new(
        id: "PTK158",
        title: Text(nameof(Resources.PTK158_Title)),
        messageFormat: Text(nameof(Resources.PTK158_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK158_Description)),
        helpLinkUri: HelpLinks.For("PTK158"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK243 = new(
        id: "PTK243",
        title: Text(nameof(Resources.PTK243_Title)),
        messageFormat: Text(nameof(Resources.PTK243_Message)),
        category: Categories.Security,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK243_Description)),
        helpLinkUri: HelpLinks.For("PTK243"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK244 = new(
        id: "PTK244",
        title: Text(nameof(Resources.PTK244_Title)),
        messageFormat: Text(nameof(Resources.PTK244_Message)),
        category: Categories.Security,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK244_Description)),
        helpLinkUri: HelpLinks.For("PTK244"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK300 = new(
        id: "PTK300",
        title: Text(nameof(Resources.PTK300_Title)),
        messageFormat: Text(nameof(Resources.PTK300_Message)),
        category: Categories.Exceptions,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK300_Description)),
        helpLinkUri: HelpLinks.For("PTK300"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK301 = new(
        id: "PTK301",
        title: Text(nameof(Resources.PTK301_Title)),
        messageFormat: Text(nameof(Resources.PTK301_Message)),
        category: Categories.Exceptions,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK301_Description)),
        helpLinkUri: HelpLinks.For("PTK301"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK303 = new(
        id: "PTK303",
        title: Text(nameof(Resources.PTK303_Title)),
        messageFormat: Text(nameof(Resources.PTK303_Message)),
        category: Categories.Exceptions,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK303_Description)),
        helpLinkUri: HelpLinks.For("PTK303"),
        customTags: Tags);

    private static LocalizableResourceString Text(string name) => new(name, Resources.ResourceManager, typeof(Resources));
}
