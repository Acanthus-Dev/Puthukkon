using System.Text;
using System.Text.RegularExpressions;

namespace Puthukkon.Cli;

/// <summary>Case-insensitive glob: <c>*</c> and <c>?</c> stay within a path segment, <c>**</c> crosses segments.</summary>
internal sealed class Glob
{
    private readonly Regex _regex;

    public Glob(string pattern)
    {
        var text = pattern.Trim().Replace('\\', '/');
        if (text.StartsWith("./", StringComparison.Ordinal))
            text = text[2..];

        // A plain name ("Tests", "*.g.cs", "legacy/") matches at any depth and includes everything below it.
        var anyDepth = !text.TrimEnd('/').Contains('/');
        text = text.TrimEnd('/');

        var regex = new StringBuilder(anyDepth ? "^(?:.*/)?" : "^");
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '*' && i + 1 < text.Length && text[i + 1] == '*')
            {
                i++;
                if (i + 1 < text.Length && text[i + 1] == '/')
                {
                    i++;
                    regex.Append("(?:.*/)?");
                }
                else
                {
                    regex.Append(".*");
                }
            }
            else
            {
                regex.Append(text[i] switch
                {
                    '*' => "[^/]*",
                    '?' => "[^/]",
                    var c => Regex.Escape(c.ToString()),
                });
            }
        }

        _regex = new Regex(regex.Append("(?:/.*)?$").ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    public bool IsMatch(string path) => _regex.IsMatch(path.Replace('\\', '/'));

    public static IReadOnlyList<Glob> All(IEnumerable<string> patterns) => [.. patterns.Select(p => new Glob(p))];
}
