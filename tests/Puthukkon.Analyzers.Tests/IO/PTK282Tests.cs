using System.Threading.Tasks;
using Puthukkon.Analyzers.IO;
using Puthukkon.CodeFixes.IO;

namespace Puthukkon.Analyzers.Tests.IO;

public class PTK282Tests : RuleTests<PTK282_GetFilesAnalyzer, PTK282_GetFilesCodeFix>
{
    protected override string Positive =>
        """
        using System.IO;
        class C { void M() { foreach (var f in {|PTK282:Directory.GetFiles("a")|}) File.ReadAllText(f); } }
        """;

    [Fact]
    public Task Enumerates() => Fix(
        """
        using System.IO;
        using System.Linq;
        class C
        {
            void M(DirectoryInfo d)
            {
                foreach (var f in {|PTK282:Directory.GetFiles("a", "*.txt")|}) System.Console.WriteLine(f);
                foreach (var f in {|PTK282:d.GetDirectories()|}) System.Console.WriteLine(f.Name);
                foreach (var f in {|PTK282:Directory.GetFiles("a")|}) File.Delete(f);
                foreach (var f in {|PTK282:Directory.GetFiles("a")|}) M(d);
                var any = {|PTK282:Directory.GetFiles("a")|}.Any();
                var all = Directory.GetFiles("a");
                var list = {|PTK282:Directory.GetFiles("a")|}.Take(5).ToList();
                foreach (var f in {|PTK282:Directory.GetFiles("a")|}.Take(5)) System.Console.WriteLine(f);
                var kept = {|PTK282:Directory.GetFiles("a")|}.Take(5);
                foreach (var f in {|PTK282:Directory.GetFiles("a")|}.Take(5)) File.Delete(f);
                var sorted = Directory.GetFiles("a").OrderBy(f => f).ToList();
            }
        }
        """,
        """
        using System.IO;
        using System.Linq;
        class C
        {
            void M(DirectoryInfo d)
            {
                foreach (var f in Directory.EnumerateFiles("a", "*.txt")) System.Console.WriteLine(f);
                foreach (var f in d.EnumerateDirectories()) System.Console.WriteLine(f.Name);
                foreach (var f in {|PTK282:Directory.GetFiles("a")|}) File.Delete(f);
                foreach (var f in {|PTK282:Directory.GetFiles("a")|}) M(d);
                var any = Directory.EnumerateFiles("a").Any();
                var all = Directory.GetFiles("a");
                var list = Directory.EnumerateFiles("a").Take(5).ToList();
                foreach (var f in Directory.EnumerateFiles("a").Take(5)) System.Console.WriteLine(f);
                var kept = {|PTK282:Directory.GetFiles("a")|}.Take(5);
                foreach (var f in {|PTK282:Directory.GetFiles("a")|}.Take(5)) File.Delete(f);
                var sorted = Directory.GetFiles("a").OrderBy(f => f).ToList();
            }
        }
        """);
}
