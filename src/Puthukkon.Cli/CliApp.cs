using System.CommandLine;
using Puthukkon.Cli.Commands;

namespace Puthukkon.Cli;

/// <summary>Command tree and error handling.</summary>
internal static class CliApp
{
    public static async Task<int> RunAsync(string[] args, CliHost host, CancellationToken cancellationToken = default)
    {
        var root = new RootCommand("Puthukkon finds legacy C# patterns and rewrites them with modern .NET APIs.")
        {
            ScanCommand.Create(host),
            FixCommand.Create(host),
            ReportCommand.Create(host),
            ScanCommand.CreateScore(host),
            ReportCommand.CreateRules(host),
            ScanCommand.CreateBaseline(host),
            InitCommand.Create(host),
        };

        var parse = root.Parse(args);
        if (parse.Errors.Count > 0)
        {
            foreach (var error in parse.Errors)
                host.Error.WriteLine("error: " + error.Message);
            return ExitCodes.InvalidArguments;
        }

        try
        {
            var configuration = new InvocationConfiguration { Output = host.Out, Error = host.Error, EnableDefaultExceptionHandler = false };
            return await parse.InvokeAsync(configuration, cancellationToken);
        }
        catch (CliException e)
        {
            host.Error.WriteLine("error: " + e.Message);
            return e.ExitCode;
        }
        catch (Exception e)
        {
            host.Error.WriteLine("Unexpected error: " + e);
            return ExitCodes.Unexpected;
        }
    }
}
