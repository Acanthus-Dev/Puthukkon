using System.Reflection;
using Spectre.Console;

namespace Puthukkon.Cli;

/// <summary>Everything the commands take from the outside world, so tests can replace it.</summary>
internal sealed record CliHost(
    IAnsiConsole Console,
    TextWriter Out,
    TextWriter Error,
    TextReader In,
    TimeProvider Time,
    string Directory,
    bool IsInteractive)
{
    /// <summary>Wide enough that messages are not wrapped when the output goes to a file or a CI log.</summary>
    private const int RedirectedWidth = 10_000;

    public static CliHost System()
    {
        var console = AnsiConsole.Console;
        if (global::System.Console.IsOutputRedirected)
            console.Profile.Width = RedirectedWidth;

        return new(
            console,
            global::System.Console.Out,
            global::System.Console.Error,
            global::System.Console.In,
            TimeProvider.System,
            Environment.CurrentDirectory,
            !global::System.Console.IsInputRedirected);
    }

    /// <summary>Package version without the commit hash.</summary>
    public string Version { get; init; } =
        (typeof(CliHost).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0").Split('+')[0];

    public string FullPath(string path) => Path.GetFullPath(path, Directory);

    public void Warn(string message) => Error.WriteLine("warning: " + message);
}
