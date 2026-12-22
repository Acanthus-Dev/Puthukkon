using System.Collections.Immutable;
using System.IO;
using Microsoft.CodeAnalysis.Testing;

namespace Puthukkon.Analyzers.Tests;

/// <summary>Pinned packages and reference assembly sets used by the tests.</summary>
public static class TestPackages
{
    public static readonly PackageIdentity NewtonsoftJson = new("Newtonsoft.Json", "13.0.3");
    public static readonly PackageIdentity HttpJson = new("System.Net.Http.Json", "8.0.1");
    public static readonly PackageIdentity Mvvm = new("CommunityToolkit.Mvvm", "8.4.0");
    public static readonly PackageIdentity Logging = new("Microsoft.Extensions.Logging.Abstractions", "8.0.2");
    public static readonly PackageIdentity HttpFactory = new("Microsoft.Extensions.Http", "8.0.1");
    public static readonly PackageIdentity Configuration = new("System.Configuration.ConfigurationManager", "8.0.1");
    public static readonly PackageIdentity SqlClient = new("System.Data.SqlClient", "4.8.6");
}

/// <summary>Projects the rules are tested against.</summary>
public enum Target
{
    Net472,
    Net472Newtonsoft,
    Net472Packages,
    Net80,
    Net100,
}

internal static class Targets
{
    private static readonly ReferenceAssemblies Net472 = ReferenceAssemblies.NetFramework.Net472.Default
        .AddAssemblies(ImmutableArray.Create("System.Net.Http", "System.Configuration"));

    private static readonly ReferenceAssemblies Net472Newtonsoft = Net472.AddPackages(ImmutableArray.Create(TestPackages.NewtonsoftJson));

    private static readonly ReferenceAssemblies Net472Packages = Net472.AddPackages(ImmutableArray.Create(
        TestPackages.NewtonsoftJson, TestPackages.HttpJson, TestPackages.Mvvm, TestPackages.Logging, TestPackages.HttpFactory));

    private static readonly ReferenceAssemblies Net80 = ReferenceAssemblies.Net.Net80.AddPackages(ImmutableArray.Create(
        TestPackages.NewtonsoftJson, TestPackages.Mvvm, TestPackages.Logging));

    private static readonly ReferenceAssemblies Net100 = new ReferenceAssemblies(
            "net10.0",
            new PackageIdentity("Microsoft.NETCore.App.Ref", "10.0.0"),
            Path.Combine("ref", "net10.0"))
        .AddPackages(ImmutableArray.Create(
            TestPackages.NewtonsoftJson, TestPackages.Mvvm, TestPackages.Logging, TestPackages.HttpFactory,
            TestPackages.Configuration, TestPackages.SqlClient));

    public static ReferenceAssemblies For(Target target) => target switch
    {
        Target.Net472 => Net472,
        Target.Net472Newtonsoft => Net472Newtonsoft,
        Target.Net472Packages => Net472Packages,
        Target.Net80 => Net80,
        _ => Net100,
    };
}
