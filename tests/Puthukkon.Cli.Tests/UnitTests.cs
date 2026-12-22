namespace Puthukkon.Cli.Tests;

public class GlobTests
{
    [Theory]
    [InlineData("Tests", "src/Tests/A.cs", true)]
    [InlineData("*.g.cs", "a/b/C.g.cs", true)]
    [InlineData("src/**/Old", "src/a/b/Old/X.cs", true)]
    [InlineData("src/**/Old", "src/Old/X.cs", true)]
    [InlineData("**/Migrations/**", "a/Migrations/M1.cs", true)]
    [InlineData("./src/A.cs", "src/a.cs", true)]
    [InlineData(@"src\A.cs", "src/A.cs", true)]
    [InlineData("App?", "App1", true)]
    [InlineData("App", "Application", false)]
    [InlineData("src/*.cs", "src/a/B.cs", false)]
    [InlineData("a.c", "abc", false)]
    public void Matches(string pattern, string path, bool expected) => Assert.Equal(expected, new Glob(pattern).IsMatch(path));
}

public class ScoringTests
{
    [Fact]
    public void No_findings_is_100_even_without_code() => Assert.Equal(100, Scoring.Calculate(0, []).Value);

    [Fact]
    public void Weights_follow_severity()
    {
        var score = Scoring.Calculate(1000, [("PTK001", ReportSeverity.Warning), ("PTK013", ReportSeverity.Suggestion), ("PTK030", ReportSeverity.Info)]);

        Assert.Equal(4.5, score.WeightedFindings);
        Assert.Equal(91, score.Value);
        Assert.Equal(["Async", "Config", "Http"], score.Categories.Keys);
        Assert.Equal(94, score.Categories["Http"]);
    }

    [Fact]
    public void Never_negative() => Assert.Equal(0, Scoring.Calculate(1, [("PTK001", ReportSeverity.Error)]).Value);
}

public class RuleSelectionTests
{
    [Fact]
    public void Ids_and_categories_can_be_mixed()
    {
        var rules = RuleSelection.Select(RuleSelection.Split(["ptk001, GUARDS"]), ["PTK022"]);
        Assert.Equal(["PTK001", "PTK020", "PTK021", "PTK023", "PTK024"], rules.Select(r => r.Id));
    }

    [Fact]
    public void Unknown_names_are_rejected()
    {
        var error = Assert.Throws<CliException>(() => RuleSelection.Select(["PTK999"], []));
        Assert.Equal(ExitCodes.InvalidArguments, error.ExitCode);
    }

    [Fact]
    public void Excluding_everything_is_rejected() => Assert.Throws<CliException>(() => RuleSelection.Select(["PTK001"], ["http"]));
}

public class ConfigFileTests
{
    [Fact]
    public void Found_in_a_parent_folder()
    {
        using var folder = new TempFolder();
        folder.Write("puthukkon.json", """{ "mode": "aggressive", /* why */ "options": { "json.target": "system_text_json" }, }""");
        folder.Write("src/a/x.txt", "");

        var config = ConfigFile.Find(folder.File("src/a"));

        Assert.Equal("aggressive", config.Mode);
        Assert.Equal("system_text_json", config.Options["json.target"]);
        Assert.Equal(folder.Path, config.Directory);
    }

    [Fact]
    public void Search_stops_at_the_repository_root()
    {
        using var folder = new TempFolder();
        folder.Write("puthukkon.json", """{ "mode": "aggressive" }""");
        folder.Write("repo/.git/HEAD", "");

        Assert.Null(ConfigFile.Find(folder.File("repo")).Mode);
    }

    [Fact]
    public void Typos_are_rejected()
    {
        using var folder = new TempFolder();
        folder.Write("puthukkon.json", """{ "moode": "aggressive" }""");

        Assert.Equal(ExitCodes.InvalidArguments, Assert.Throws<CliException>(() => ConfigFile.Find(folder.Path)).ExitCode);
    }
}

public class UnifiedDiffTests
{
    [Fact]
    public void Equal_texts_have_no_diff() => Assert.Equal("", UnifiedDiff.Create("a.cs", "x\n", "x\n"));

    [Fact]
    public Task Shows_hunks_with_context()
    {
        var before = string.Concat(Enumerable.Range(1, 30).Select(i => $"line {i}\n"));
        var after = before.Replace("line 3\n", "line three\n").Replace("line 20\n", "").Replace("line 30\n", "line 30\nline 31");
        return Verify(UnifiedDiff.Create("src/a.cs", before, after));
    }

    [Theory]
    [InlineData("", "a\n")]
    [InlineData("a\n", "")]
    [InlineData("a", "a\n")]
    [InlineData("a\nb\nc\n", "c\nb\na\n")]
    [InlineData("a\r\nb\r\n", "a\r\nx\r\nb\r\n")]
    public async Task Git_can_apply_it(string before, string after)
    {
        using var folder = new TempFolder();
        folder.Write("f.txt", before);
        await folder.CommitAsync();
        folder.Write("change.patch", UnifiedDiff.Create("f.txt", before, after));

        await folder.RunAsync("git", "apply", "--unidiff-zero", "--whitespace=nowarn", "change.patch");

        Assert.Equal(after, folder.Read("f.txt"));
    }

    [Fact]
    public async Task Git_can_apply_random_edits()
    {
        var random = new Random(42);
        for (var round = 0; round < 15; round++)
        {
            var before = string.Concat(Enumerable.Range(0, random.Next(1, 40)).Select(_ => $"{random.Next(6)}\n"));
            var lines = before.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();
            for (var i = 0; i < 5; i++)
                lines.Insert(random.Next(lines.Count + 1), "new " + i);
            lines.RemoveAt(random.Next(lines.Count));
            await Git_can_apply_it(before, string.Join('\n', lines) + "\n");
        }
    }
}

public class ScanTargetTests
{
    [Fact]
    public void A_folder_with_projects_ignores_build_output()
    {
        using var folder = new TempFolder();
        folder.Write("a/A.csproj", "");
        folder.Write("b/B.csproj", "");
        folder.Write("b/obj/C.csproj", "");

        var target = ScanTarget.Resolve(folder.Path);

        Assert.False(target.IsSolution);
        Assert.Equal(["A.csproj", "B.csproj"], target.Projects.Select(Path.GetFileName));
    }

    [Fact]
    public void A_solution_in_the_folder_wins()
    {
        using var folder = new TempFolder();
        folder.Write("App.slnx", "");
        folder.Write("a/A.csproj", "");

        Assert.Equal(folder.File("App.slnx"), ScanTarget.Resolve(folder.Path).Path);
    }

    [Theory]
    [InlineData("A.sln", "B.sln")]
    [InlineData("readme.txt", null)]
    public void Unclear_folders_are_rejected(string first, string? second)
    {
        using var folder = new TempFolder();
        folder.Write(first, "");
        if (second is not null)
            folder.Write(second, "");

        Assert.Equal(ExitCodes.InvalidArguments, Assert.Throws<CliException>(() => ScanTarget.Resolve(folder.Path)).ExitCode);
    }
}

public class RuleEngineTests
{
    private static Microsoft.CodeAnalysis.Project Project(string? puthukkonJson)
    {
        var workspace = new Microsoft.CodeAnalysis.AdhocWorkspace();
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(p => !Path.GetFileName(p).StartsWith("Puthukkon.", StringComparison.Ordinal))
            .Select(p => Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(p));
        var project = workspace.AddProject("App", Microsoft.CodeAnalysis.LanguageNames.CSharp)
            .WithCompilationOptions(new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary))
            .WithMetadataReferences(references)
            .AddDocument("C.cs", "public class C { object M() => new System.Collections.ArrayList(); }", filePath: "/app/C.cs").Project;
        return puthukkonJson is null ? project : project.AddAdditionalDocument("puthukkon.json", puthukkonJson, filePath: "/app/puthukkon.json").Project;
    }

    [Fact]
    public async Task Runs_rules_from_the_table()
    {
        var diagnostics = await RuleEngine.AnalyzeAsync(Project(null), [Puthukkon.Core.RuleCatalog.Find("PTK171")!], new Dictionary<string, string>(), default);
        Assert.Equal("PTK171", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public async Task The_command_line_selection_wins_over_the_projects_puthukkon_json()
    {
        // The CLI reads puthukkon.json itself and merges it with --rules; the copy the package adds must not undo that.
        var diagnostics = await RuleEngine.AnalyzeAsync(
            Project("""{ "excludeRules": ["PTK171"] }"""), [Puthukkon.Core.RuleCatalog.Find("PTK171")!], new Dictionary<string, string>(), default);
        Assert.Equal("PTK171", Assert.Single(diagnostics).Id);
    }
}

public class ConfigSchemaTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));

    [Fact]
    public void Rules_json_matches_its_schema() =>
        ReportTests.AssertValid("rules.schema.json", File.ReadAllText(Path.Combine(Root, "src", "Puthukkon.Core", "rules.json")));

    [Fact]
    public void A_full_puthukkon_json_matches_its_schema() => ReportTests.AssertValid("puthukkon.schema.json", """
        {
          "$schema": "https://raw.githubusercontent.com/SamuraiKenshin/Puthukkon/main/docs/schemas/puthukkon.schema.json",
          "mode": "standard", "severity": "suggestion", "rules": ["http", "PTK010"], "excludeRules": ["PTK030"], "project": "src/*",
          "exclude": ["**/Migrations/**"], "baseline": ".puthukkon-baseline.json", "failOn": "new", "options": { "json.target": "system_text_json" }
        }
        """);
}
