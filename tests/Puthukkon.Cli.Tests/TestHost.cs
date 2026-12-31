using System.Reflection;
using System.Runtime.CompilerServices;
using Spectre.Console;

namespace Puthukkon.Cli.Tests;

/// <summary>Runs the CLI in process with captured output, a fixed clock and a fixed version.</summary>
internal sealed class TestHost(string directory, string input = "", bool interactive = false)
{
    private readonly StringWriter _out = new();
    private readonly StringWriter _error = new();

    public string Out => _out.ToString().ReplaceLineEndings("\n");

    public string Error => _error.ToString().ReplaceLineEndings("\n");

    public Task<int> RunAsync(params string[] args)
    {
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Out = new AnsiConsoleOutput(_out),
            // Otherwise Spectre.Console detects GitHub Actions and writes escape codes.
            Enrichment = new ProfileEnrichment { UseDefaultEnrichers = false },
        });
        console.Profile.Width = 1000;
        console.Profile.Capabilities.Unicode = true;
        var host = new CliHost(console, _out, _error, new StringReader(input), new FixedTime(), directory, interactive) { Version = "1.2.3" };
        return CliApp.RunAsync(args, host, TestContext.Current.CancellationToken);
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
    }
}

/// <summary>A folder that is deleted after the test.</summary>
internal sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        Path = Directory.CreateTempSubdirectory("puthukkon").FullName;

        // On macOS the temp folder is a link; MSBuild reports real paths.
        Path = new DirectoryInfo(Path).ResolveLinkTarget(true)?.FullName ?? Path;
    }

    public string Path { get; }

    public string File(string name) => System.IO.Path.Combine(Path, name);

    public string Write(string name, string text)
    {
        var path = File(name);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, text);
        return path;
    }

    public string Read(string name) => System.IO.File.ReadAllText(File(name));

    /// <summary>Copies a sample solution without build output, together with the shared props files.</summary>
    public void CopySample(string name)
    {
        var samples = typeof(TempFolder).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "Samples").Value!;
        foreach (var file in Directory.EnumerateFiles(samples, "*", new EnumerationOptions { AttributesToSkip = 0 }))
            System.IO.File.Copy(file, File(System.IO.Path.GetFileName(file)));
        foreach (var file in Directory.EnumerateFiles(System.IO.Path.Combine(samples, name), "*", SearchOption.AllDirectories))
        {
            var relative = System.IO.Path.GetRelativePath(samples, file);
            if (!relative.Split(System.IO.Path.DirectorySeparatorChar).Any(s => s is "bin" or "obj" or "puthukkon-report"))
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(File(relative))!);
                System.IO.File.Copy(file, File(relative));
            }
        }
    }

    public async Task<string> RunAsync(string tool, params string[] arguments)
    {
        var (exitCode, output) = await Processes.RunAsync(tool, arguments, Path, TestContext.Current.CancellationToken);
        Assert.True(exitCode == 0, $"{tool} {string.Join(' ', arguments)} failed:\n{output}");
        return output;
    }

    /// <summary>Commits everything, so the dirty-tree guard is satisfied.</summary>
    public async Task CommitAsync()
    {
        Write(".gitignore", "bin/\nobj/\nputhukkon-report/\n");
        await RunAsync("git", "init", "-q");
        await RunAsync("git", "config", "core.autocrlf", "false"); // Git for Windows changes line endings by default.
        await RunAsync("git", "add", "-A");
        await RunAsync("git", "-c", "user.name=test", "-c", "user.email=test@example.com", "-c", "commit.gpgsign=false", "commit", "-qm", "sample");
    }

    public void Dispose()
    {
        foreach (var file in new DirectoryInfo(Path).EnumerateFiles("*", SearchOption.AllDirectories))
            file.Attributes = FileAttributes.Normal;
        Directory.Delete(Path, recursive: true);
    }
}

internal static class Setup
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        UseProjectRelativeDirectory("Snapshots");
        VerifierSettings.DontScrubDateTimes();
        VerifierSettings.DontScrubGuids();
    }
}
