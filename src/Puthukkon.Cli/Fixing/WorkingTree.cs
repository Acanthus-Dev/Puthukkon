using System.ComponentModel;

namespace Puthukkon.Cli.Fixing;

internal enum TreeState
{
    Clean,
    Dirty,
    NoRepository,
}

/// <summary>Asks git whether there are uncommitted changes that a fix run would get mixed up with.</summary>
internal static class WorkingTree
{
    public static async Task<TreeState> StateAsync(string directory, CancellationToken cancellationToken)
    {
        try
        {
            var (exitCode, output) = await Processes.RunAsync("git", ["status", "--porcelain"], directory, cancellationToken);
            return exitCode != 0 ? TreeState.NoRepository : string.IsNullOrWhiteSpace(output) ? TreeState.Clean : TreeState.Dirty;
        }
        catch (Win32Exception)
        {
            return TreeState.NoRepository;
        }
    }
}
