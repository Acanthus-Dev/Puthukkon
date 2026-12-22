using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Puthukkon.Cli.Analysis;
using Puthukkon.CodeFixes;

namespace Puthukkon.Cli.Fixing;

/// <summary>New content of one file.</summary>
internal sealed record FileChange(string Path, string RelativePath, string Before, string After, Encoding Encoding, IReadOnlyDictionary<string, int> Fixes, IReadOnlySet<string> Projects)
{
    public string Diff => UnifiedDiff.Create(RelativePath, Before, After);

    public void Apply() => File.WriteAllText(Path, After, Encoding);

    public void Undo() => File.WriteAllText(Path, Before, Encoding);
}

/// <summary>Computes all fixes in memory; nothing is written here.</summary>
internal static class Fixer
{
    /// <summary>Fixing one finding can expose another one, e.g. nested blocking calls.</summary>
    private const int MaxPasses = 5;

    public static async Task<IReadOnlyList<FileChange>> FixAsync(LoadedSolution loaded, ScanSettings settings, CancellationToken cancellationToken)
    {
        var solution = loaded.Solution;
        var included = loaded.Projects.Where(p => settings.Includes(p, loaded)).Select(p => p.Id).ToHashSet();
        var counts = new Dictionary<string, Dictionary<string, int>>();

        foreach (var rule in settings.Rules)
        {
            if (RuleEngine.FixFor(rule.Id) is not { } fix)
                continue;

            for (var pass = 0; pass < MaxPasses; pass++)
            {
                var work = await FindAsync(loaded, solution, included, settings with { Rules = [rule] }, cancellationToken);
                if (work.Count == 0)
                    break;

                foreach (var (path, (document, diagnostics)) in work.OrderBy(w => w.Key, StringComparer.Ordinal))
                {
                    var before = await document.GetTextAsync(cancellationToken);
                    var after = KeepLineEndings(before, await (await fix.FixDocumentAsync(document, diagnostics, cancellationToken)).GetTextAsync(cancellationToken));
                    if (after.ContentEquals(before))
                        continue;

                    // The same file can be part of several projects or frameworks.
                    foreach (var id in solution.GetDocumentIdsWithFilePath(path))
                        solution = solution.WithDocumentText(id, after);

                    var perFile = counts.TryGetValue(path, out var known) ? known : counts[path] = [];
                    perFile[rule.Id] = perFile.GetValueOrDefault(rule.Id) + diagnostics.Length;
                }
            }
        }

        var changes = new List<FileChange>();
        foreach (var (path, fixes) in counts.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            var ids = solution.GetDocumentIdsWithFilePath(path);
            var before = await loaded.Solution.GetDocument(ids[0])!.GetTextAsync(cancellationToken);
            var after = await solution.GetDocument(ids[0])!.GetTextAsync(cancellationToken);
            if (!after.ContentEquals(before))
            {
                changes.Add(new FileChange(
                    path,
                    loaded.Relative(path),
                    before.ToString(),
                    after.ToString(),
                    before.Encoding ?? new UTF8Encoding(false),
                    fixes,
                    ids.Select(i => solution.GetProject(i.ProjectId)!.FilePath!).ToHashSet()));
            }
        }

        return changes;
    }

    /// <summary>Fixable findings per file. With several frameworks, all of them must offer the fix.</summary>
    private static async Task<Dictionary<string, (Document Document, ImmutableArray<Diagnostic> Diagnostics)>> FindAsync(
        LoadedSolution loaded, Solution solution, HashSet<ProjectId> included, ScanSettings settings, CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, (Document, ImmutableArray<Diagnostic>)>();
        foreach (var project in included.Select(id => solution.GetProject(id)!).OrderBy(p => p.Name, StringComparer.Ordinal))
        {
            var byFile = (await RuleEngine.AnalyzeAsync(project, settings.Rules, settings.Options, cancellationToken))
                .Where(PuthukkonCodeFixProvider.IsFixable)
                .ToLookup(d => d.Location.SourceTree!.FilePath);

            foreach (var document in project.Documents.Where(d => Scanner.IsUserCode(loaded, settings, d)))
            {
                var found = byFile[document.FilePath!].ToImmutableArray();
                if (result.TryGetValue(document.FilePath!, out var other))
                {
                    var spans = found.Select(d => d.Location.SourceSpan).ToHashSet();
                    result[document.FilePath!] = (other.Item1, [.. other.Item2.Where(d => spans.Contains(d.Location.SourceSpan))]);
                }
                else
                {
                    result[document.FilePath!] = (document, found);
                }
            }
        }

        return result.Where(r => !r.Value.Item2.IsEmpty).ToDictionary();
    }

    /// <summary>The formatter inserts the platform's line ends; a file that uses one style keeps it.</summary>
    private static SourceText KeepLineEndings(SourceText before, SourceText after)
    {
        var text = before.ToString();
        var windows = text.Contains("\r\n", StringComparison.Ordinal);
        if (windows && text.Replace("\r\n", "", StringComparison.Ordinal).Contains('\n'))
            return after;

        var normalized = after.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        return SourceText.From(windows ? normalized.Replace("\n", "\r\n", StringComparison.Ordinal) : normalized, before.Encoding, before.ChecksumAlgorithm);
    }
}
