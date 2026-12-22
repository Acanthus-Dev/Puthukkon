namespace Puthukkon.Cli.Tests;

/// <summary>Commands and argument errors that need no MSBuild.</summary>
public class CommandTests
{
    [Theory]
    [InlineData("scna", ".")]
    [InlineData("scan", ".", "--mode", "wild")]
    [InlineData("scan", ".", "--report", "pdf")]
    [InlineData("scan", "missing.sln")]
    [InlineData("scan", ".", "--fail-on", "new")]
    [InlineData("scan", ".", "--baseline", "missing.json")]
    [InlineData("scan", ".", "--rules", "nope")]
    [InlineData("fix", ".")]
    [InlineData("fix", ".", "--rules", "PTK003")]
    [InlineData("fix", ".", "--rules", "PTK001", "--interactive")]
    [InlineData("fix", ".", "--rules", "PTK001", "--max-files", "0")]
    public async Task Invalid_arguments_end_with_2(params string[] args)
    {
        using var folder = new TempFolder();
        folder.Write("App.csproj", "<Project />");
        var host = new TestHost(folder.Path);

        Assert.Equal(ExitCodes.InvalidArguments, await host.RunAsync(args));
        Assert.StartsWith("error: ", host.Error);
        Assert.Equal("", host.Out);
    }

    [Fact]
    public async Task A_broken_project_ends_with_3()
    {
        using var folder = new TempFolder();
        folder.Write("App.csproj", "<Project Sdk=\"Does.Not.Exist\" />");
        Assert.Equal(ExitCodes.LoadFailure, await new TestHost(folder.Path).RunAsync("scan", "."));
    }

    [Fact]
    public async Task Uncommitted_changes_stop_fix()
    {
        using var folder = new TempFolder();
        folder.Write("App.csproj", "<Project />");
        await folder.CommitAsync();
        folder.Write("new.cs", "");
        var host = new TestHost(folder.Path);

        Assert.Equal(ExitCodes.InvalidArguments, await host.RunAsync("fix", ".", "--rules", "PTK001"));
        Assert.Contains("--allow-dirty", host.Error);
    }

    [Theory]
    [InlineData("table")]
    [InlineData("markdown")]
    [InlineData("json")]
    public async Task Rules(string format)
    {
        var host = new TestHost(".");
        Assert.Equal(0, await host.RunAsync("rules", "--format", format));
        Assert.All(Puthukkon.Core.RuleCatalog.All, r => Assert.Contains(r.Id, host.Out));
    }

    [Fact]
    public async Task Init_adds_its_section_once()
    {
        using var folder = new TempFolder();
        folder.Write(".editorconfig", "root = true");

        Assert.Equal(0, await new TestHost(folder.Path).RunAsync("init"));
        var first = folder.Read(".editorconfig");
        Assert.Equal(0, await new TestHost(folder.Path).RunAsync("init"));

        Assert.StartsWith("root = true\n\n# Puthukkon", first);
        Assert.Contains("puthukkon.mode = standard", first);
        Assert.Equal(first, folder.Read(".editorconfig"));
    }
}
