using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Puthukkon.Core;

/// <summary>
/// The <c>"rules"</c> and <c>"excludeRules"</c> lists of the user's <c>puthukkon.json</c>, so that one file turns rules
/// on and off in the CLI, Visual Studio and <c>dotnet build</c> alike.
/// </summary>
/// <remarks>
/// The package passes the file to the compiler as an <c>AdditionalFiles</c> item, the only file access analyzers may
/// use. Entries are rule IDs or category names, ignoring case, exactly as in the CLI. Unknown names and invalid JSON
/// are ignored here: the CLI reports them, and an analyzer cannot.
/// </remarks>
public sealed class RuleSwitches
{
    /// <summary>The name of the user's file.</summary>
    public const string FileName = "puthukkon.json";

    /// <summary>Every rule on: no file, or nothing in it about rules.</summary>
    public static readonly RuleSwitches All = new(ImmutableArray<string>.Empty, ImmutableArray<string>.Empty);

    private static readonly ConditionalWeakTable<SourceText, RuleSwitches> Cache = new();

    private RuleSwitches(ImmutableArray<string> include, ImmutableArray<string> exclude)
    {
        Include = include;
        Exclude = exclude;
    }

    /// <summary>Rule IDs or categories to run; empty for all.</summary>
    public ImmutableArray<string> Include { get; }

    /// <summary>Rule IDs or categories to leave out.</summary>
    public ImmutableArray<string> Exclude { get; }

    /// <summary>True when the path names a <c>puthukkon.json</c>.</summary>
    public static bool IsConfigFile(string? path)
    {
        if (path is null)
            return false;

        var name = path.Substring(Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\')) + 1);
        return string.Equals(name, FileName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The switches of a compilation, read once per file text and shared by all rules.</summary>
    public static RuleSwitches For(AnalyzerOptions options, CancellationToken cancellationToken)
    {
        foreach (var file in options.AdditionalFiles)
        {
            if (IsConfigFile(file.Path) && file.GetText(cancellationToken) is { } text)
                return Cache.GetValue(text, Read);
        }

        return All;
    }

    /// <summary>Reads the switches from the text of a <c>puthukkon.json</c>.</summary>
    public static RuleSwitches Read(SourceText text) => Read(text.ToString());

    /// <summary>Reads the switches from the text of a <c>puthukkon.json</c>.</summary>
    public static RuleSwitches Read(string json)
    {
        try
        {
            if (MiniJson.Parse(json) is not Dictionary<string, object?> root)
                return All;

            var include = Names(root, "rules");
            var exclude = Names(root, "excludeRules");
            return include.IsEmpty && exclude.IsEmpty ? All : new RuleSwitches(include, exclude);
        }
        catch (FormatException)
        {
            return All;
        }
    }

    /// <summary>Whether the rule runs.</summary>
    public bool IsEnabled(string id)
    {
        if (Include.IsEmpty && Exclude.IsEmpty)
            return true;

        var category = RuleCatalog.Find(id)?.Category;
        bool Named(string name) => Same(name, id) || (category is not null && Same(name, category));
        return (Include.IsEmpty || Include.Any(Named)) && !Exclude.Any(Named);
    }

    private static ImmutableArray<string> Names(Dictionary<string, object?> root, string key) =>
        root.TryGetValue(key, out var value) && value is List<object?> list
            ? list.OfType<string>().Select(s => s.Trim()).Where(s => s.Length > 0).ToImmutableArray()
            : ImmutableArray<string>.Empty;

    private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
