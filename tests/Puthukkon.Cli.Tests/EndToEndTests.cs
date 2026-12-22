namespace Puthukkon.Cli.Tests;

/// <summary>Real MSBuild runs on copies of the sample solutions.</summary>
public class SampleTests
{
    private const string AllFixable = "http,async,guards,mvvm,logging";

    [Fact]
    public async Task Clean_code_has_no_findings()
    {
        using var folder = new TempFolder();
        folder.CopySample("Clean10");
        await folder.RunAsync("dotnet", "restore", "Clean10");
        var host = new TestHost(folder.Path);

        Assert.True(await host.RunAsync("scan", "Clean10", "--severity", "info", "--fail-on", "any") == 0, host.Out + host.Error);
    }

    [Theory]
    [InlineData("Legacy472", "Legacy472.sln")]
    [InlineData("Modern10", "Modern10.slnx")]
    public async Task Scan_fix_build_test_rescan(string sample, string solution)
    {
        using var folder = new TempFolder();
        folder.CopySample(sample);
        await folder.RunAsync("dotnet", "restore", $"{sample}/{solution}");
        await folder.CommitAsync();

        var scan = new TestHost(folder.Path);
        Assert.True(await scan.RunAsync("scan", $"{sample}/{solution}", "--severity", "info", "--report", "json", "--output", "before") == 0, scan.Error);
        var before = Report.Load(folder.File("before/puthukkon-report.json"));
        await Verify(string.Join('\n', before.Findings.Select(f => $"{f.File}:{f.Line} {f.RuleId} {f.Severity}{(f.Fixable ? " fixable" : "")}")))
            .UseParameters(sample);

        // The report itself is not part of the sample.
        File.Move(folder.File("before/puthukkon-report.json"), folder.File("obj.json"));
        var fix = new TestHost(folder.Path);
        Assert.True(await fix.RunAsync("fix", $"{sample}/{solution}", "--rules", AllFixable, "--allow-dirty") == 0, fix.Out + fix.Error);

        // .NET Framework tests need Windows; the build above covers the other systems.
        if (sample != "Legacy472" || OperatingSystem.IsWindows())
            await folder.RunAsync("dotnet", "test", $"{sample}/{solution}", "--nologo");

        var rescan = new TestHost(folder.Path);
        Assert.Equal(0, await rescan.RunAsync("scan", $"{sample}/{solution}", "--severity", "info", "--report", "json", "--output", "after", "--compare", "obj.json"));
        var after = Report.Load(folder.File("after/puthukkon-report.json"));
        Assert.DoesNotContain(after.Findings, f => f.Fixable);
        Assert.True(after.Comparison!.Fixed >= before.Findings.Count(f => f.Fixable));
        Assert.True(after.Score.WeightedFindings < before.Score.WeightedFindings);
    }
}

/// <summary>Small generated projects for gates, rollback and multi-targeting.</summary>
public class SmallProjectTests
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
          </PropertyGroup>
        </Project>
        """;

    private const string Guarded = "using System;\r\n\r\npublic class A\r\n{\r\n    public A(object x)\r\n    {\r\n        if (x == null)\r\n            throw new ArgumentNullException(nameof(x));\r\n    }\r\n}\r\n";

    [Fact]
    public async Task A_fix_that_breaks_the_build_is_rolled_back_per_project()
    {
        // The un-awaited call becomes warning CS4014 once Log returns a task, and this project treats it as an error.
        const string Breaks = """
            using System.Threading.Tasks;

            public class B
            {
                public async Task Run()
                {
                    Log();
                    await Task.Yield();
                }

                private async void Log() => await Task.Yield();
            }
            """;
        using var folder = new TempFolder();
        folder.Write("Good/Good.csproj", Project);
        folder.Write("Good/A.cs", Guarded);
        folder.Write("Bad/Bad.csproj", Project);
        folder.Write("Bad/B.cs", Breaks);
        await Task.WhenAll(folder.RunAsync("dotnet", "restore", "Good"), folder.RunAsync("dotnet", "restore", "Bad"));
        var host = new TestHost(folder.Path);

        Assert.Equal(ExitCodes.FixRolledBack, await host.RunAsync("fix", ".", "--rules", "PTK011,PTK020", "--allow-dirty"));

        Assert.Equal(Breaks, folder.Read("Bad/B.cs"));
        Assert.Contains("ThrowIfNull(x);\r\n", folder.Read("Good/A.cs"));
        Assert.Contains("Bad/Bad.csproj", host.Error);
        Assert.Contains("CS4014", host.Error);
    }

    [Fact]
    public async Task Dry_run_interactive_and_limits()
    {
        using var folder = new TempFolder();
        folder.Write("App.csproj", Project);
        folder.Write("A.cs", Guarded);
        folder.Write("B.cs", Guarded.Replace("class A", "class B").Replace("public A", "public B"));
        await folder.RunAsync("dotnet", "restore");
        await folder.CommitAsync();

        var dry = new TestHost(folder.Path);
        Assert.Equal(0, await dry.RunAsync("fix", ".", "--rules", "guards", "--dry-run"));
        Assert.Contains("+++ b/B.cs", dry.Out);
        Assert.Equal("", await folder.RunAsync("git", "status", "--porcelain"));

        var ask = new TestHost(folder.Path, "n\ny\n", interactive: true);
        Assert.Equal(0, await ask.RunAsync("fix", ".", "--rules", "guards", "--interactive", "--verify-build", "false"));
        Assert.Equal(Guarded, folder.Read("A.cs"));

        // Untouched line ends: the file used CRLF before and still does.
        var fixedText = folder.Read("B.cs");
        Assert.Contains("ArgumentNullException.ThrowIfNull(x);\r\n", fixedText);
        Assert.DoesNotContain('\n', fixedText.Replace("\r\n", ""));

        folder.Write("B.cs", Guarded.Replace("class A", "class B").Replace("public A", "public B"));
        var limited = new TestHost(folder.Path);
        Assert.Equal(0, await limited.RunAsync("fix", ".", "--rules", "guards", "--max-files", "1", "--verify-build", "false"));
        Assert.Contains("--max-files", limited.Error);
        Assert.Contains("Changed 1 file(s)", limited.Out);
    }

    [Fact]
    public async Task Baseline_gate_configuration_and_filters()
    {
        using var folder = new TempFolder();
        folder.Write("App.csproj", Project);
        folder.Write("A.cs", Guarded);
        folder.Write("Old/B.cs", Guarded.Replace("class A", "class B").Replace("public A", "public B"));
        folder.Write("puthukkon.json", """{ "exclude": ["Old"], "baseline": "known.json", "failOn": "new" }""");
        await folder.RunAsync("dotnet", "restore");

        var baseline = new TestHost(folder.Path);
        Assert.True(await baseline.RunAsync("baseline", ".", "--output", "known.json") == 0, baseline.Error);
        Assert.Contains("Wrote 1 finding", baseline.Out);
        Assert.Equal(0, await new TestHost(folder.Path).RunAsync("scan"));
        Assert.Equal(ExitCodes.Success, await new TestHost(folder.Path).RunAsync("score"));

        // Moving the known finding is fine, a new one is not.
        folder.Write("A.cs", "\n\n" + Guarded.Replace("    }\r\n}", "    }\r\n\r\n    void M(object y)\r\n    {\r\n        if (y == null)\r\n            throw new ArgumentNullException(nameof(y));\r\n    }\r\n}"));
        var gate = new TestHost(folder.Path);
        Assert.Equal(ExitCodes.GateFailed, await gate.RunAsync("scan"));
        Assert.Contains("1 new finding", gate.Error);

        // Command line options win over puthukkon.json.
        Assert.Equal(0, await new TestHost(folder.Path).RunAsync("scan", "--fail-on", "none"));
    }

    [Fact]
    public async Task Multi_targeted_code_is_only_fixed_when_every_framework_has_the_api()
    {
        using var folder = new TempFolder();
        folder.Write("App.csproj", Project
            .Replace("<TargetFramework>net10.0</TargetFramework>", "<TargetFrameworks>net10.0;netstandard2.0</TargetFrameworks>"));
        folder.Write("A.cs", Guarded);
        await folder.RunAsync("dotnet", "restore");
        var host = new TestHost(folder.Path);

        Assert.True(await host.RunAsync("scan", ".", "--report", "json", "--output", "out") == 0, host.Error);
        var report = Report.Load(folder.File("out/puthukkon-report.json"));
        Assert.Equal(["net10.0", "netstandard2.0"], Assert.Single(report.Projects).Frameworks);
        Assert.False(Assert.Single(report.Findings).Fixable);

        Assert.Equal(0, await new TestHost(folder.Path).RunAsync("fix", ".", "--rules", "guards", "--allow-dirty"));
        Assert.Equal(Guarded, folder.Read("A.cs"));
    }

    [Fact]
    public async Task Unrestored_projects_end_with_3()
    {
        using var folder = new TempFolder();
        folder.Write("App.csproj", Project);
        folder.Write("A.cs", Guarded);
        var host = new TestHost(folder.Path);

        Assert.Equal(ExitCodes.LoadFailure, await host.RunAsync("scan"));
        Assert.Contains("dotnet restore", host.Error);
    }
}
