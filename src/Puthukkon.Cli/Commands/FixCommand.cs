using System.CommandLine;
using Microsoft.CodeAnalysis;
using Puthukkon.Cli.Analysis;
using Puthukkon.Cli.Configuration;
using Puthukkon.Cli.Fixing;

namespace Puthukkon.Cli.Commands;

/// <summary><c>fix</c>: applies fixes for the rules that were asked for, then proves that the solution still builds.</summary>
internal static class FixCommand
{
    public static Command Create(CliHost host)
    {
        var common = new CommonOptions();
        common.Rules.Required = true;
        common.Rules.Description += " Required: fixes are opt-in.";
        var dryRun = new Option<bool>("--dry-run") { Description = "Print a unified diff and change nothing." };
        var interactive = new Option<bool>("--interactive") { Description = "Show the diff and ask for every file." };
        var maxFiles = new Option<int?>("--max-files") { Description = "Change at most this many files." };
        var verify = new Option<bool>("--verify-build") { Description = "Build afterwards and roll back projects that fail; default true.", DefaultValueFactory = _ => true };
        var allowDirty = new Option<bool>("--allow-dirty") { Description = "Run even if git has uncommitted changes." };
        maxFiles.Validators.Add(r =>
        {
            if (r.GetValueOrDefault<int?>() < 1)
                r.AddError("--max-files must be 1 or more.");
        });
        var command = new Command("fix", "Apply automatic fixes for the given rules.") { dryRun, interactive, maxFiles, verify, allowDirty };
        common.AddTo(command);

        command.SetAction(async (parse, ct) =>
        {
            var target = common.Target(host, parse);
            var settings = common.Settings(parse, ConfigFile.Find(target.Root));
            if (!settings.Rules.Any(r => r.HasFix))
                throw CliException.Invalid($"None of the selected rules has an automatic fix: {string.Join(", ", settings.Rules.Select(r => r.Id))}.");
            if (parse.GetValue(interactive) && !host.IsInteractive)
                throw CliException.Invalid("--interactive needs a terminal.");

            var writes = !parse.GetValue(dryRun);
            if (writes && !parse.GetValue(allowDirty))
                await CheckTreeAsync(host, target, ct);

            using var loaded = await common.LoadAsync(host, parse, target, ct);
            var changes = await Fixer.FixAsync(loaded, settings, ct);
            var limit = parse.GetValue(maxFiles) ?? int.MaxValue;
            if (changes.Count > limit)
            {
                host.Warn($"{changes.Count} files can be fixed; only the first {limit} are changed because of --max-files.");
                changes = [.. changes.Take(limit)];
            }

            if (!writes)
            {
                foreach (var change in changes)
                    host.Out.Write(change.Diff);
                host.Error.WriteLine($"Dry run: {changes.Count} file(s) would change.");
                return ExitCodes.Success;
            }

            if (parse.GetValue(interactive))
                changes = Confirm(host, changes);

            foreach (var change in changes)
                change.Apply();
            Summarize(host, changes);
            if (changes.Count == 0 || !parse.GetValue(verify))
                return ExitCodes.Success;

            host.Out.WriteLine("Building to verify the fixes...");
            var result = await VerifyAsync(parse, common, target, loaded, changes, ct);
            if (result.Succeeded)
            {
                host.Out.WriteLine("Build succeeded.");
                return ExitCodes.Success;
            }

            host.Error.WriteLine($"The build failed after fixing. Rolled back {result.RolledBack.Count} of {changes.Count} file(s) in: {string.Join(", ", result.FailedProjects.Select(loaded.Relative))}");
            host.Error.WriteLine(result.Output.Trim());
            return ExitCodes.FixRolledBack;
        });
        return command;
    }

    private static async Task<Verification> VerifyAsync(
        ParseResult parse, CommonOptions common, ScanTarget target, LoadedSolution loaded, IReadOnlyList<FileChange> changes, CancellationToken cancellationToken)
    {
        var order = loaded.Solution.GetProjectDependencyGraph().GetTopologicallySortedProjects(cancellationToken)
            .Select(id => loaded.Solution.GetProject(id)!)
            .Where(p => p.Language == LanguageNames.CSharp)
            .Select(p => p.FilePath!)
            .Distinct()
            .ToList();
        try
        {
            return await BuildVerifier.VerifyAsync(target, changes, order, parse.GetValue(common.Configuration), parse.GetValue(common.Framework), cancellationToken);
        }
        catch
        {
            // Never leave unverified changes behind when the build could not even be started or was cancelled.
            foreach (var change in changes)
                change.Undo();
            throw;
        }
    }

    private static async Task CheckTreeAsync(CliHost host, ScanTarget target, CancellationToken cancellationToken)
    {
        switch (await WorkingTree.StateAsync(target.Root, cancellationToken))
        {
            case TreeState.Dirty:
                throw CliException.Invalid("There are uncommitted changes. Commit or stash them first, or pass --allow-dirty.");
            case TreeState.NoRepository:
                host.Warn("This folder is not in a git repository, so the changes cannot be reviewed or undone with git.");
                break;
        }
    }

    private static List<FileChange> Confirm(CliHost host, IReadOnlyList<FileChange> changes)
    {
        var accepted = new List<FileChange>();
        foreach (var change in changes)
        {
            host.Out.Write(change.Diff);
            host.Out.Write($"Apply to {change.RelativePath}? [y]es, [n]o, [q]uit: ");
            switch (host.In.ReadLine()?.Trim().ToLowerInvariant())
            {
                case "y" or "yes":
                    accepted.Add(change);
                    break;
                case "q" or "quit" or null:
                    return accepted;
            }
        }

        return accepted;
    }

    private static void Summarize(CliHost host, IReadOnlyList<FileChange> changes)
    {
        foreach (var change in changes)
            host.Out.WriteLine($"{change.RelativePath}: {string.Join(", ", change.Fixes.Select(f => $"{f.Key} ×{f.Value}"))}");
        host.Out.WriteLine($"Changed {changes.Count} file(s), fixed {changes.Sum(c => c.Fixes.Values.Sum())} finding(s).");
    }
}
