using System.Text;

namespace Puthukkon.Cli.Fixing;

/// <summary>Minimal unified diff (Myers) in the format <c>git apply</c> reads.</summary>
internal static class UnifiedDiff
{
    private const int Context = 3;

    public static string Create(string path, string before, string after)
    {
        var old = Lines(before);
        var @new = Lines(after);
        var edits = Edits(old, @new);
        if (edits.All(e => e.Kind == ' '))
            return "";

        var text = new StringBuilder().Append("--- a/").Append(path).Append('\n').Append("+++ b/").Append(path).Append('\n');
        var index = 0;
        while ((index = edits.FindIndex(index, e => e.Kind != ' ')) >= 0)
        {
            var start = Math.Max(0, index - Context);
            var end = index;
            for (var i = index; i < edits.Count && i <= end + 2 * Context; i++)
            {
                if (edits[i].Kind != ' ')
                    end = i;
            }

            var stop = Math.Min(edits.Count, end + Context + 1);
            var hunk = edits.GetRange(start, stop - start);
            var oldCount = hunk.Count(e => e.Kind != '+');
            var newCount = hunk.Count(e => e.Kind != '-');
            var oldBefore = edits.Take(start).Count(e => e.Kind != '+');
            var newBefore = edits.Take(start).Count(e => e.Kind != '-');
            text.Append($"@@ -{Range(oldBefore, oldCount)} +{Range(newBefore, newCount)} @@\n");
            foreach (var (kind, line) in hunk)
            {
                text.Append(kind).Append(line);
                if (!line.EndsWith('\n'))
                    text.Append("\n\\ No newline at end of file\n");
            }

            index = stop;
        }

        return text.ToString();
    }

    private static string Range(int before, int count) => $"{(count == 0 ? before : before + 1)},{count}";

    private static List<string> Lines(string text)
    {
        var lines = new List<string>();
        for (var start = 0; start < text.Length;)
        {
            var end = text.IndexOf('\n', start);
            end = end < 0 ? text.Length : end + 1;
            lines.Add(text[start..end]);
            start = end;
        }

        return lines;
    }

    private static List<(char Kind, string Line)> Edits(List<string> a, List<string> b)
    {
        var max = a.Count + b.Count;
        var furthest = new int[2 * max + 2];
        var trace = new List<int[]>();
        for (var d = 0; d <= max; d++)
        {
            trace.Add((int[])furthest.Clone());
            for (var k = -d; k <= d; k += 2)
            {
                var x = k == -d || (k != d && furthest[max + k - 1] < furthest[max + k + 1])
                    ? furthest[max + k + 1]
                    : furthest[max + k - 1] + 1;
                var y = x - k;
                while (x < a.Count && y < b.Count && a[x] == b[y])
                    (x, y) = (x + 1, y + 1);

                furthest[max + k] = x;
                if (x >= a.Count && y >= b.Count)
                    return Backtrack(a, b, trace, d, max);
            }
        }

        return [];
    }

    private static List<(char, string)> Backtrack(List<string> a, List<string> b, List<int[]> trace, int depth, int max)
    {
        var edits = new List<(char, string)>();
        var (x, y) = (a.Count, b.Count);
        for (var d = depth; d >= 0; d--)
        {
            var furthest = trace[d];
            var k = x - y;
            var down = k == -d || (k != d && furthest[max + k - 1] < furthest[max + k + 1]);
            var previousK = down ? k + 1 : k - 1;
            var previousX = d == 0 ? 0 : furthest[max + previousK];
            var previousY = d == 0 ? 0 : previousX - previousK;
            while (x > previousX && y > previousY && a[x - 1] == b[y - 1])
            {
                edits.Add((' ', a[x - 1]));
                (x, y) = (x - 1, y - 1);
            }

            if (d > 0)
                edits.Add(down ? ('+', b[y - 1]) : ('-', a[x - 1]));
            (x, y) = (previousX, previousY);
        }

        edits.Reverse();
        return edits;
    }
}
