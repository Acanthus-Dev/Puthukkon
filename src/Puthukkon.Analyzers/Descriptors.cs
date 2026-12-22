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

    private static LocalizableResourceString Text(string name) => new(name, Resources.ResourceManager, typeof(Resources));
}
