using Puthukkon.Cli.Analysis;

namespace Puthukkon.Cli.Fixing;

/// <summary>Outcome of the build after fixing.</summary>
internal sealed record Verification(IReadOnlyList<FileChange> RolledBack, IReadOnlyList<string> FailedProjects, string Output)
{
    public bool Succeeded => RolledBack.Count == 0 && FailedProjects.Count == 0;
}

/// <summary>Builds after fixing and restores the files of every project that no longer builds.</summary>
internal static class BuildVerifier
{
    public static async Task<Verification> VerifyAsync(
        ScanTarget target,
        IReadOnlyList<FileChange> changes,
        IReadOnlyList<string> projectsInBuildOrder,
        string? configuration,
        string? framework,
        CancellationToken cancellationToken)
    {
        var everything = target.IsSolution ? [target.Path] : target.Projects;
        var (succeeded, output) = await BuildAllAsync(everything, projectsInBuildOrder, configuration, framework, cancellationToken);
        if (succeeded)
            return new Verification([], [], "");

        // Dependencies come first, so a project is only blamed for its own changes.
        var active = changes.ToList();
        var rolledBack = new List<FileChange>();
        var failed = new List<string>();
        foreach (var project in projectsInBuildOrder.Where(p => changes.Any(c => c.Projects.Contains(p))))
        {
            if (await BuildAsync(project, projectsInBuildOrder, configuration, framework, cancellationToken) is (true, _))
                continue;

            failed.Add(project);
            foreach (var change in active.Where(c => c.Projects.Contains(project)).ToList())
            {
                change.Undo();
                active.Remove(change);
                rolledBack.Add(change);
            }
        }

        // Something that depends on a changed project broke, or a rollback broke another project: undo the rest too.
        if (active.Count > 0 && !(await BuildAllAsync(everything, projectsInBuildOrder, configuration, framework, cancellationToken)).Succeeded)
        {
            foreach (var change in active)
                change.Undo();
            rolledBack.AddRange(active);
            failed.AddRange(active.SelectMany(c => c.Projects).Distinct().Except(failed));
        }

        return new Verification(rolledBack, failed, output);
    }

    private static async Task<(bool Succeeded, string Output)> BuildAllAsync(
        IEnumerable<string> paths, IReadOnlyList<string> projects, string? configuration, string? framework, CancellationToken cancellationToken)
    {
        foreach (var path in paths)
        {
            var result = await BuildAsync(path, projects, configuration, framework, cancellationToken);
            if (!result.Succeeded)
                return result;
        }

        return (true, "");
    }

    private static async Task<(bool Succeeded, string Output)> BuildAsync(
        string path, IReadOnlyList<string> projects, string? configuration, string? framework, CancellationToken cancellationToken)
    {
        // The old project format is only understood by the full MSBuild that comes with Visual Studio.
        var fullMsBuild = OperatingSystem.IsWindows() && projects.Any(p => !Workspaces.IsSdkStyle(p));
        List<string> arguments = [path, "-nologo", "-v:q", "-clp:ErrorsOnly"];
        if (configuration is not null)
            arguments.Add($"-p:Configuration={configuration}");
        if (framework is not null && !path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
            arguments.Add($"-p:TargetFramework={framework}");
        if (!fullMsBuild)
            arguments.Insert(0, "build");

        var (exitCode, output) = await Processes.RunAsync(fullMsBuild ? "msbuild" : "dotnet", arguments, Path.GetDirectoryName(path)!, cancellationToken);
        return (exitCode == 0, output);
    }
}
