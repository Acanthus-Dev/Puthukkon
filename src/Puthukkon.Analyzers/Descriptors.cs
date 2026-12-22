using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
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

    public static readonly DiagnosticDescriptor PTK006 = new(
        id: "PTK006",
        title: Text(nameof(Resources.PTK006_Title)),
        messageFormat: Text(nameof(Resources.PTK006_Message)),
        category: Categories.Http,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK006_Description)),
        helpLinkUri: HelpLinks.For("PTK006"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK007 = new(
        id: "PTK007",
        title: Text(nameof(Resources.PTK007_Title)),
        messageFormat: Text(nameof(Resources.PTK007_Message)),
        category: Categories.Http,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK007_Description)),
        helpLinkUri: HelpLinks.For("PTK007"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK008 = new(
        id: "PTK008",
        title: Text(nameof(Resources.PTK008_Title)),
        messageFormat: Text(nameof(Resources.PTK008_Message)),
        category: Categories.Http,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK008_Description)),
        helpLinkUri: HelpLinks.For("PTK008"),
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

    public static readonly DiagnosticDescriptor PTK016 = new(
        id: "PTK016",
        title: Text(nameof(Resources.PTK016_Title)),
        messageFormat: Text(nameof(Resources.PTK016_Message)),
        category: Categories.Async,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK016_Description)),
        helpLinkUri: HelpLinks.For("PTK016"),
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

    public static readonly DiagnosticDescriptor PTK019 = new(
        id: "PTK019",
        title: Text(nameof(Resources.PTK019_Title)),
        messageFormat: Text(nameof(Resources.PTK019_Message)),
        category: Categories.Async,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK019_Description)),
        helpLinkUri: HelpLinks.For("PTK019"),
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

    public static readonly DiagnosticDescriptor PTK024 = new(
        id: "PTK024",
        title: Text(nameof(Resources.PTK024_Title)),
        messageFormat: Text(nameof(Resources.PTK024_Message)),
        category: Categories.Guards,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK024_Description)),
        helpLinkUri: HelpLinks.For("PTK024"),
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

    public static readonly DiagnosticDescriptor PTK032 = new(
        id: "PTK032",
        title: Text(nameof(Resources.PTK032_Title)),
        messageFormat: Text(nameof(Resources.PTK032_Message)),
        category: Categories.Config,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK032_Description)),
        helpLinkUri: HelpLinks.For("PTK032"),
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

    public static readonly DiagnosticDescriptor PTK034 = new(
        id: "PTK034",
        title: Text(nameof(Resources.PTK034_Title)),
        messageFormat: Text(nameof(Resources.PTK034_Message)),
        category: Categories.Config,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK034_Description)),
        helpLinkUri: HelpLinks.For("PTK034"),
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

    public static readonly DiagnosticDescriptor PTK051 = new(
        id: "PTK051",
        title: Text(nameof(Resources.PTK051_Title)),
        messageFormat: Text(nameof(Resources.PTK051_Message)),
        category: Categories.Json,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK051_Description)),
        helpLinkUri: HelpLinks.For("PTK051"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK052 = new(
        id: "PTK052",
        title: Text(nameof(Resources.PTK052_Title)),
        messageFormat: Text(nameof(Resources.PTK052_Message)),
        category: Categories.Json,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK052_Description)),
        helpLinkUri: HelpLinks.For("PTK052"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK053 = new(
        id: "PTK053",
        title: Text(nameof(Resources.PTK053_Title)),
        messageFormat: Text(nameof(Resources.PTK053_Message)),
        category: Categories.Json,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK053_Description)),
        helpLinkUri: HelpLinks.For("PTK053"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK054 = new(
        id: "PTK054",
        title: Text(nameof(Resources.PTK054_Title)),
        messageFormat: Text(nameof(Resources.PTK054_Message)),
        category: Categories.Performance,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK054_Description)),
        helpLinkUri: HelpLinks.For("PTK054"),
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

    public static readonly DiagnosticDescriptor PTK064 = new(
        id: "PTK064",
        title: Text(nameof(Resources.PTK064_Title)),
        messageFormat: Text(nameof(Resources.PTK064_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK064_Description)),
        helpLinkUri: HelpLinks.For("PTK064"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK065 = new(
        id: "PTK065",
        title: Text(nameof(Resources.PTK065_Title)),
        messageFormat: Text(nameof(Resources.PTK065_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK065_Description)),
        helpLinkUri: HelpLinks.For("PTK065"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK066 = new(
        id: "PTK066",
        title: Text(nameof(Resources.PTK066_Title)),
        messageFormat: Text(nameof(Resources.PTK066_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK066_Description)),
        helpLinkUri: HelpLinks.For("PTK066"),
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

    public static readonly DiagnosticDescriptor PTK074 = new(
        id: "PTK074",
        title: Text(nameof(Resources.PTK074_Title)),
        messageFormat: Text(nameof(Resources.PTK074_Message)),
        category: Categories.Logging,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK074_Description)),
        helpLinkUri: HelpLinks.For("PTK074"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK075 = new(
        id: "PTK075",
        title: Text(nameof(Resources.PTK075_Title)),
        messageFormat: Text(nameof(Resources.PTK075_Message)),
        category: Categories.Logging,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK075_Description)),
        helpLinkUri: HelpLinks.For("PTK075"),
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

    public static readonly DiagnosticDescriptor PTK085 = new(
        id: "PTK085",
        title: Text(nameof(Resources.PTK085_Title)),
        messageFormat: Text(nameof(Resources.PTK085_Message)),
        category: Categories.Concurrency,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK085_Description)),
        helpLinkUri: HelpLinks.For("PTK085"),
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

    public static readonly DiagnosticDescriptor PTK087 = new(
        id: "PTK087",
        title: Text(nameof(Resources.PTK087_Title)),
        messageFormat: Text(nameof(Resources.PTK087_Message)),
        category: Categories.Concurrency,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK087_Description)),
        helpLinkUri: HelpLinks.For("PTK087"),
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

    public static readonly DiagnosticDescriptor PTK092 = new(
        id: "PTK092",
        title: Text(nameof(Resources.PTK092_Title)),
        messageFormat: Text(nameof(Resources.PTK092_Message)),
        category: Categories.Language,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK092_Description)),
        helpLinkUri: HelpLinks.For("PTK092"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK093 = new(
        id: "PTK093",
        title: Text(nameof(Resources.PTK093_Title)),
        messageFormat: Text(nameof(Resources.PTK093_Message)),
        category: Categories.Language,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK093_Description)),
        helpLinkUri: HelpLinks.For("PTK093"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK094 = new(
        id: "PTK094",
        title: Text(nameof(Resources.PTK094_Title)),
        messageFormat: Text(nameof(Resources.PTK094_Message)),
        category: Categories.Language,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK094_Description)),
        helpLinkUri: HelpLinks.For("PTK094"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK095 = new(
        id: "PTK095",
        title: Text(nameof(Resources.PTK095_Title)),
        messageFormat: Text(nameof(Resources.PTK095_Message)),
        category: Categories.Language,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK095_Description)),
        helpLinkUri: HelpLinks.For("PTK095"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK096 = new(
        id: "PTK096",
        title: Text(nameof(Resources.PTK096_Title)),
        messageFormat: Text(nameof(Resources.PTK096_Message)),
        category: Categories.Language,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK096_Description)),
        helpLinkUri: HelpLinks.For("PTK096"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK097 = new(
        id: "PTK097",
        title: Text(nameof(Resources.PTK097_Title)),
        messageFormat: Text(nameof(Resources.PTK097_Message)),
        category: Categories.Performance,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK097_Description)),
        helpLinkUri: HelpLinks.For("PTK097"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK098 = new(
        id: "PTK098",
        title: Text(nameof(Resources.PTK098_Title)),
        messageFormat: Text(nameof(Resources.PTK098_Message)),
        category: Categories.Performance,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK098_Description)),
        helpLinkUri: HelpLinks.For("PTK098"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK099 = new(
        id: "PTK099",
        title: Text(nameof(Resources.PTK099_Title)),
        messageFormat: Text(nameof(Resources.PTK099_Message)),
        category: Categories.Data,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK099_Description)),
        helpLinkUri: HelpLinks.For("PTK099"),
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

    public static readonly DiagnosticDescriptor PTK101 = new(
        id: "PTK101",
        title: Text(nameof(Resources.PTK101_Title)),
        messageFormat: Text(nameof(Resources.PTK101_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK101_Description)),
        helpLinkUri: HelpLinks.For("PTK101"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK102 = new(
        id: "PTK102",
        title: Text(nameof(Resources.PTK102_Title)),
        messageFormat: Text(nameof(Resources.PTK102_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK102_Description)),
        helpLinkUri: HelpLinks.For("PTK102"),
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

    public static readonly DiagnosticDescriptor PTK105 = new(
        id: "PTK105",
        title: Text(nameof(Resources.PTK105_Title)),
        messageFormat: Text(nameof(Resources.PTK105_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK105_Description)),
        helpLinkUri: HelpLinks.For("PTK105"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK106 = new(
        id: "PTK106",
        title: Text(nameof(Resources.PTK106_Title)),
        messageFormat: Text(nameof(Resources.PTK106_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK106_Description)),
        helpLinkUri: HelpLinks.For("PTK106"),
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

    public static readonly DiagnosticDescriptor PTK108 = new(
        id: "PTK108",
        title: Text(nameof(Resources.PTK108_Title)),
        messageFormat: Text(nameof(Resources.PTK108_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK108_Description)),
        helpLinkUri: HelpLinks.For("PTK108"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK109 = new(
        id: "PTK109",
        title: Text(nameof(Resources.PTK109_Title)),
        messageFormat: Text(nameof(Resources.PTK109_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: false,
        description: Text(nameof(Resources.PTK109_Description)),
        helpLinkUri: HelpLinks.For("PTK109"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK110 = new(
        id: "PTK110",
        title: Text(nameof(Resources.PTK110_Title)),
        messageFormat: Text(nameof(Resources.PTK110_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK110_Description)),
        helpLinkUri: HelpLinks.For("PTK110"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK111 = new(
        id: "PTK111",
        title: Text(nameof(Resources.PTK111_Title)),
        messageFormat: Text(nameof(Resources.PTK111_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK111_Description)),
        helpLinkUri: HelpLinks.For("PTK111"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK112 = new(
        id: "PTK112",
        title: Text(nameof(Resources.PTK112_Title)),
        messageFormat: Text(nameof(Resources.PTK112_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK112_Description)),
        helpLinkUri: HelpLinks.For("PTK112"),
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

    public static readonly DiagnosticDescriptor PTK114 = new(
        id: "PTK114",
        title: Text(nameof(Resources.PTK114_Title)),
        messageFormat: Text(nameof(Resources.PTK114_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK114_Description)),
        helpLinkUri: HelpLinks.For("PTK114"),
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

    public static readonly DiagnosticDescriptor PTK116 = new(
        id: "PTK116",
        title: Text(nameof(Resources.PTK116_Title)),
        messageFormat: Text(nameof(Resources.PTK116_Message)),
        category: Categories.Web,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK116_Description)),
        helpLinkUri: HelpLinks.For("PTK116"),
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

    public static readonly DiagnosticDescriptor PTK170 = new(
        id: "PTK170",
        title: Text(nameof(Resources.PTK170_Title)),
        messageFormat: Text(nameof(Resources.PTK170_Message)),
        category: Categories.Performance,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK170_Description)),
        helpLinkUri: HelpLinks.For("PTK170"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK171 = new(
        id: "PTK171",
        title: Text(nameof(Resources.PTK171_Title)),
        messageFormat: Text(nameof(Resources.PTK171_Message)),
        category: Categories.Performance,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK171_Description)),
        helpLinkUri: HelpLinks.For("PTK171"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK172 = new(
        id: "PTK172",
        title: Text(nameof(Resources.PTK172_Title)),
        messageFormat: Text(nameof(Resources.PTK172_Message)),
        category: Categories.Performance,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK172_Description)),
        helpLinkUri: HelpLinks.For("PTK172"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK174 = new(
        id: "PTK174",
        title: Text(nameof(Resources.PTK174_Title)),
        messageFormat: Text(nameof(Resources.PTK174_Message)),
        category: Categories.Language,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK174_Description)),
        helpLinkUri: HelpLinks.For("PTK174"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK175 = new(
        id: "PTK175",
        title: Text(nameof(Resources.PTK175_Title)),
        messageFormat: Text(nameof(Resources.PTK175_Message)),
        category: Categories.Performance,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK175_Description)),
        helpLinkUri: HelpLinks.For("PTK175"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK176 = new(
        id: "PTK176",
        title: Text(nameof(Resources.PTK176_Title)),
        messageFormat: Text(nameof(Resources.PTK176_Message)),
        category: Categories.Performance,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK176_Description)),
        helpLinkUri: HelpLinks.For("PTK176"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK177 = new(
        id: "PTK177",
        title: Text(nameof(Resources.PTK177_Title)),
        messageFormat: Text(nameof(Resources.PTK177_Message)),
        category: Categories.Performance,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK177_Description)),
        helpLinkUri: HelpLinks.For("PTK177"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK190 = new(
        id: "PTK190",
        title: Text(nameof(Resources.PTK190_Title)),
        messageFormat: Text(nameof(Resources.PTK190_Message)),
        category: Categories.Testing,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK190_Description)),
        helpLinkUri: HelpLinks.For("PTK190"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK191 = new(
        id: "PTK191",
        title: Text(nameof(Resources.PTK191_Title)),
        messageFormat: Text(nameof(Resources.PTK191_Message)),
        category: Categories.Testing,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: false,
        description: Text(nameof(Resources.PTK191_Description)),
        helpLinkUri: HelpLinks.For("PTK191"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK192 = new(
        id: "PTK192",
        title: Text(nameof(Resources.PTK192_Title)),
        messageFormat: Text(nameof(Resources.PTK192_Message)),
        category: Categories.Testing,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK192_Description)),
        helpLinkUri: HelpLinks.For("PTK192"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK210 = new(
        id: "PTK210",
        title: Text(nameof(Resources.PTK210_Title)),
        messageFormat: Text(nameof(Resources.PTK210_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK210_Description)),
        helpLinkUri: HelpLinks.For("PTK210"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK211 = new(
        id: "PTK211",
        title: Text(nameof(Resources.PTK211_Title)),
        messageFormat: Text(nameof(Resources.PTK211_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK211_Description)),
        helpLinkUri: HelpLinks.For("PTK211"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK212 = new(
        id: "PTK212",
        title: Text(nameof(Resources.PTK212_Title)),
        messageFormat: Text(nameof(Resources.PTK212_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK212_Description)),
        helpLinkUri: HelpLinks.For("PTK212"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK213 = new(
        id: "PTK213",
        title: Text(nameof(Resources.PTK213_Title)),
        messageFormat: Text(nameof(Resources.PTK213_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK213_Description)),
        helpLinkUri: HelpLinks.For("PTK213"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK214 = new(
        id: "PTK214",
        title: Text(nameof(Resources.PTK214_Title)),
        messageFormat: Text(nameof(Resources.PTK214_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK214_Description)),
        helpLinkUri: HelpLinks.For("PTK214"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK215 = new(
        id: "PTK215",
        title: Text(nameof(Resources.PTK215_Title)),
        messageFormat: Text(nameof(Resources.PTK215_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK215_Description)),
        helpLinkUri: HelpLinks.For("PTK215"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK216 = new(
        id: "PTK216",
        title: Text(nameof(Resources.PTK216_Title)),
        messageFormat: Text(nameof(Resources.PTK216_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK216_Description)),
        helpLinkUri: HelpLinks.For("PTK216"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK217 = new(
        id: "PTK217",
        title: Text(nameof(Resources.PTK217_Title)),
        messageFormat: Text(nameof(Resources.PTK217_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK217_Description)),
        helpLinkUri: HelpLinks.For("PTK217"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK218 = new(
        id: "PTK218",
        title: Text(nameof(Resources.PTK218_Title)),
        messageFormat: Text(nameof(Resources.PTK218_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK218_Description)),
        helpLinkUri: HelpLinks.For("PTK218"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK219 = new(
        id: "PTK219",
        title: Text(nameof(Resources.PTK219_Title)),
        messageFormat: Text(nameof(Resources.PTK219_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK219_Description)),
        helpLinkUri: HelpLinks.For("PTK219"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK220 = new(
        id: "PTK220",
        title: Text(nameof(Resources.PTK220_Title)),
        messageFormat: Text(nameof(Resources.PTK220_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK220_Description)),
        helpLinkUri: HelpLinks.For("PTK220"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK221 = new(
        id: "PTK221",
        title: Text(nameof(Resources.PTK221_Title)),
        messageFormat: Text(nameof(Resources.PTK221_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK221_Description)),
        helpLinkUri: HelpLinks.For("PTK221"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK222 = new(
        id: "PTK222",
        title: Text(nameof(Resources.PTK222_Title)),
        messageFormat: Text(nameof(Resources.PTK222_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK222_Description)),
        helpLinkUri: HelpLinks.For("PTK222"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK223 = new(
        id: "PTK223",
        title: Text(nameof(Resources.PTK223_Title)),
        messageFormat: Text(nameof(Resources.PTK223_Message)),
        category: Categories.Upgrade,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK223_Description)),
        helpLinkUri: HelpLinks.For("PTK223"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK240 = new(
        id: "PTK240",
        title: Text(nameof(Resources.PTK240_Title)),
        messageFormat: Text(nameof(Resources.PTK240_Message)),
        category: Categories.Security,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK240_Description)),
        helpLinkUri: HelpLinks.For("PTK240"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK241 = new(
        id: "PTK241",
        title: Text(nameof(Resources.PTK241_Title)),
        messageFormat: Text(nameof(Resources.PTK241_Message)),
        category: Categories.Security,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK241_Description)),
        helpLinkUri: HelpLinks.For("PTK241"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK242 = new(
        id: "PTK242",
        title: Text(nameof(Resources.PTK242_Title)),
        messageFormat: Text(nameof(Resources.PTK242_Message)),
        category: Categories.Security,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK242_Description)),
        helpLinkUri: HelpLinks.For("PTK242"),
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

    public static readonly DiagnosticDescriptor PTK280 = new(
        id: "PTK280",
        title: Text(nameof(Resources.PTK280_Title)),
        messageFormat: Text(nameof(Resources.PTK280_Message)),
        category: Categories.IO,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK280_Description)),
        helpLinkUri: HelpLinks.For("PTK280"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK281 = new(
        id: "PTK281",
        title: Text(nameof(Resources.PTK281_Title)),
        messageFormat: Text(nameof(Resources.PTK281_Message)),
        category: Categories.IO,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK281_Description)),
        helpLinkUri: HelpLinks.For("PTK281"),
        customTags: Tags);

    public static readonly DiagnosticDescriptor PTK282 = new(
        id: "PTK282",
        title: Text(nameof(Resources.PTK282_Title)),
        messageFormat: Text(nameof(Resources.PTK282_Message)),
        category: Categories.IO,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK282_Description)),
        helpLinkUri: HelpLinks.For("PTK282"),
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

    public static readonly DiagnosticDescriptor PTK302 = new(
        id: "PTK302",
        title: Text(nameof(Resources.PTK302_Title)),
        messageFormat: Text(nameof(Resources.PTK302_Message)),
        category: Categories.Exceptions,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: Text(nameof(Resources.PTK302_Description)),
        helpLinkUri: HelpLinks.For("PTK302"),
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

    /// <summary>Finds a descriptor by rule ID, or returns null.</summary>
    internal static DiagnosticDescriptor? Find(string id) => Lookup.ById.TryGetValue(id, out var descriptor) ? descriptor : null;

    private static LocalizableResourceString Text(string name) => new(name, Resources.ResourceManager, typeof(Resources));

    /// <summary>Built on first use, after every field above is set.</summary>
    private static class Lookup
    {
        public static readonly ImmutableDictionary<string, DiagnosticDescriptor> ById = typeof(Descriptors)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => f.GetValue(null))
            .OfType<DiagnosticDescriptor>()
            .ToImmutableDictionary(d => d.Id);
    }
}
