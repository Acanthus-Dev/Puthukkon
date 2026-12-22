using System.Collections.Immutable;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;

namespace Puthukkon.Cli.Analysis;

/// <summary>The path given on the command line, resolved to something MSBuild can open.</summary>
/// <param name="Path">Solution or project file, or the folder when it holds several projects and no solution.</param>
/// <param name="Projects">Project files to open one by one; empty when <paramref name="Path"/> is a solution.</param>
/// <param name="Root">Folder that report paths are relative to.</param>
internal sealed record ScanTarget(string Path, IReadOnlyList<string> Projects, string Root)
{
    public bool IsSolution => Projects.Count == 0;

    public string Name => System.IO.Path.GetFileName(Path.TrimEnd(System.IO.Path.DirectorySeparatorChar));

    public static ScanTarget Resolve(string path)
    {
        if (File.Exists(path))
        {
            var root = System.IO.Path.GetDirectoryName(path)!;
            return System.IO.Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".sln" or ".slnx" => new ScanTarget(path, [], root),
                ".csproj" => new ScanTarget(path, [path], root),
                _ => throw CliException.Invalid($"{path} is not a .sln, .slnx or .csproj file."),
            };
        }

        if (!Directory.Exists(path))
            throw CliException.Invalid($"{path} does not exist.");

        var solutions = Directory.GetFiles(path, "*.sln").Concat(Directory.GetFiles(path, "*.slnx")).Order(StringComparer.Ordinal).ToList();
        if (solutions.Count > 1)
            throw CliException.Invalid($"{path} holds several solutions; pass one of them: {string.Join(", ", solutions.Select(System.IO.Path.GetFileName))}.");

        if (solutions.Count == 1)
            return new ScanTarget(solutions[0], [], path);

        var projects = Directory
            .EnumerateFiles(path, "*.csproj", new EnumerationOptions { RecurseSubdirectories = true })
            .Where(p => !System.IO.Path.GetRelativePath(path, p).Split(System.IO.Path.DirectorySeparatorChar).Any(s => s is "bin" or "obj"))
            .Order(StringComparer.Ordinal)
            .ToList();
        return projects.Count == 0
            ? throw CliException.Invalid($"{path} holds no .sln, .slnx or .csproj file.")
            : new ScanTarget(projects.Count == 1 ? projects[0] : path, projects, path);
    }
}

/// <summary>A loaded solution plus everything that went wrong while loading it.</summary>
internal sealed class LoadedSolution(MSBuildWorkspace workspace, Solution solution, ScanTarget target) : IDisposable
{
    public Solution Solution { get; } = solution;

    public ScanTarget Target { get; } = target;

    /// <summary>C# projects in a stable order.</summary>
    public IReadOnlyList<Project> Projects { get; } =
        [.. solution.Projects.Where(p => p.Language == LanguageNames.CSharp).OrderBy(p => p.Name, StringComparer.Ordinal)];

    public string Relative(string path) => System.IO.Path.GetRelativePath(Target.Root, path).Replace('\\', '/');

    public void Dispose() => workspace.Dispose();
}

/// <summary>Loads solutions through MSBuild. Roslyn runs MSBuild in its own process, so no locator is needed (ADR-0006).</summary>
internal static class Workspaces
{
    public static async Task<LoadedSolution> LoadAsync(
        CliHost host,
        ScanTarget target,
        string? configuration,
        string? framework,
        bool verbose,
        CancellationToken cancellationToken)
    {
        var properties = new Dictionary<string, string>();
        if (configuration is not null)
            properties["Configuration"] = configuration;
        if (framework is not null)
            properties["TargetFramework"] = framework;

        var workspace = MSBuildWorkspace.Create(properties);
        var problems = new List<WorkspaceDiagnostic>();
        using var _ = workspace.RegisterWorkspaceFailedHandler(e =>
        {
            lock (problems)
                problems.Add(e.Diagnostic);
        });

        try
        {
            if (target.IsSolution)
            {
                await workspace.OpenSolutionAsync(target.Path, cancellationToken: cancellationToken);
            }
            else
            {
                foreach (var project in target.Projects)
                {
                    // Referenced projects are opened along the way.
                    if (!workspace.CurrentSolution.Projects.Any(p => PathEquals(p.FilePath, project)))
                        await workspace.OpenProjectAsync(project, cancellationToken: cancellationToken);
                }
            }

            var loaded = new LoadedSolution(workspace, workspace.CurrentSolution, target);
            await CheckAsync(host, loaded, problems, verbose, cancellationToken);
            return loaded;
        }
        catch (Exception e) when (e is not CliException and not OperationCanceledException)
        {
            workspace.Dispose();
            throw CliException.Load($"{target.Name} could not be loaded: {e.Message}");
        }
        catch
        {
            workspace.Dispose();
            throw;
        }
    }

    private static async Task CheckAsync(
        CliHost host, LoadedSolution loaded, List<WorkspaceDiagnostic> problems, bool verbose, CancellationToken cancellationToken)
    {
        if (verbose)
        {
            foreach (var problem in problems)
                host.Error.WriteLine($"{problem.Kind.ToString().ToLowerInvariant()}: {problem.Message}");
        }

        // A project that is silently missing would make the CI gate pass, so an incomplete load is an error.
        var missing = ExpectedProjects(loaded.Target)
            .Where(expected => !loaded.Projects.Any(p => PathEquals(p.FilePath, expected)))
            .Select(loaded.Relative)
            .ToList();
        var broken = new List<string>();
        foreach (var project in loaded.Projects)
        {
            var compilation = await project.GetCompilationAsync(cancellationToken);
            if (compilation is null || compilation.GetSpecialType(SpecialType.System_Object).TypeKind == TypeKind.Error)
                broken.Add(project.Name);
        }

        // Without packages the types they contain are unknown and rules stay silent, which would look like a clean project.
        var unrestored = loaded.Projects.Where(p => IsSdkStyle(p.FilePath!) && !IsRestored(p)).Select(p => p.Name).Distinct().ToList();
        if (missing.Count == 0 && broken.Count == 0 && loaded.Projects.Count > 0 && unrestored.Count == 0)
        {
            var failures = problems.Count(p => p.Kind == WorkspaceDiagnosticKind.Failure);
            if (failures > 0 && !verbose)
                host.Warn($"MSBuild reported {failures} problem(s) while loading. Use --verbose to see them.");
            return;
        }

        var reason = loaded.Projects.Count == 0 ? "no C# project was found"
            : missing.Count > 0 ? "these projects were not loaded: " + string.Join(", ", missing)
            : broken.Count > 0 ? "references are missing in " + string.Join(", ", broken)
            : "packages are not restored in " + string.Join(", ", unrestored);
        var details = verbose ? "" : string.Concat(problems.Take(5).Select(p => $"{Environment.NewLine}  {p.Message}"));
        throw CliException.Load($"{loaded.Target.Name}: {reason}. Run 'dotnet restore' first; .NET Framework projects in the old format need Windows and Visual Studio Build Tools.{details}");
    }

    public static bool IsSdkStyle(string project)
    {
        var root = XDocument.Load(project).Root!;
        return root.Attribute("Sdk") is not null
            || root.Elements().Any(e => e.Name.LocalName is "Sdk" || (e.Name.LocalName is "Import" && e.Attribute("Sdk") is not null));
    }

    /// <summary>NuGet writes project.assets.json to the obj folder of the project or above it.</summary>
    private static bool IsRestored(Project project)
    {
        for (var folder = System.IO.Path.GetDirectoryName(project.CompilationOutputInfo.AssemblyPath); folder is not null; folder = System.IO.Path.GetDirectoryName(folder))
        {
            if (File.Exists(System.IO.Path.Combine(folder, "project.assets.json")))
                return true;
        }

        return false;
    }

    public static IEnumerable<string> ExpectedProjects(ScanTarget target)
    {
        if (!target.IsSolution)
            return target.Projects;

        var paths = System.IO.Path.GetExtension(target.Path).Equals(".slnx", StringComparison.OrdinalIgnoreCase)
            ? XDocument.Load(target.Path).Descendants("Project").Select(p => (string?)p.Attribute("Path"))
            : File.ReadLines(target.Path).Where(l => l.StartsWith("Project(", StringComparison.Ordinal)).Select(l => l.Split('"').ElementAtOrDefault(5));

        return paths
            .OfType<string>()
            .Where(p => p.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            .Select(p => System.IO.Path.GetFullPath(p.Replace('\\', '/'), target.Root));
    }

    public static bool PathEquals(string? left, string? right) =>
        string.Equals(left, right, OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
