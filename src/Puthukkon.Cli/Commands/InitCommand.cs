using System.CommandLine;
using Puthukkon.Cli.Analysis;

namespace Puthukkon.Cli.Commands;

/// <summary><c>init</c>: writes the defaults to <c>.editorconfig</c> and optionally references the analyzer package.</summary>
internal static class InitCommand
{
    private const string Marker = "# Puthukkon";

    private const string Section = $"""
        {Marker}: https://github.com/Acanthus-Dev/Puthukkon
        [*.cs]
        # conservative | standard | aggressive
        puthukkon.mode = standard
        # keep_newtonsoft | system_text_json
        # puthukkon.json.target = system_text_json
        # field | partial_property
        # puthukkon.mvvm.style = field
        # Severity per rule: none | silent | suggestion | warning | error
        # dotnet_diagnostic.PTK001.severity = warning

        """;

    public static Command Create(CliHost host)
    {
        var path = new Argument<string>("path") { Description = "Repository or solution folder, or a solution file.", DefaultValueFactory = _ => "." };
        var addPackage = new Option<bool>("--add-package") { Description = "Also add the Acanthus.Puthukkon.Analyzers package to all projects." };
        var command = new Command("init", "Add Puthukkon defaults to .editorconfig.") { path, addPackage };
        command.SetAction(async (parse, ct) =>
        {
            var full = host.FullPath(parse.GetValue(path)!);
            var folder = Directory.Exists(full) ? full : File.Exists(full) ? Path.GetDirectoryName(full)! : throw CliException.Invalid($"{full} does not exist.");
            WriteEditorConfig(host, Path.Combine(folder, ".editorconfig"));
            return parse.GetValue(addPackage) ? await AddPackageAsync(host, full, ct) : ExitCodes.Success;
        });
        return command;
    }

    private static void WriteEditorConfig(CliHost host, string file)
    {
        var existing = File.Exists(file) ? File.ReadAllText(file) : "";
        if (existing.Contains(Marker, StringComparison.Ordinal))
        {
            host.Out.WriteLine($"{file} already has a Puthukkon section.");
            return;
        }

        var newLine = existing.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var separator = existing.Length == 0 ? "" : existing.EndsWith('\n') ? newLine : newLine + newLine;
        File.AppendAllText(file, separator + Section.ReplaceLineEndings(newLine));
        host.Out.WriteLine($"{(existing.Length == 0 ? "Created" : "Updated")} {file}");
    }

    private static async Task<int> AddPackageAsync(CliHost host, string path, CancellationToken cancellationToken)
    {
        var target = ScanTarget.Resolve(path);
        var failed = 0;
        foreach (var project in Workspaces.ExpectedProjects(target))
        {
            var (exitCode, output) = await Processes.RunAsync("dotnet", ["add", project, "package", "Acanthus.Puthukkon.Analyzers", "--prerelease"], target.Root, cancellationToken);
            if (exitCode == 0)
            {
                host.Out.WriteLine($"Added Acanthus.Puthukkon.Analyzers to {project}");
                continue;
            }

            failed++;
            host.Error.WriteLine($"error: the package could not be added to {project}");
            host.Error.WriteLine(output.Trim());
        }

        return failed == 0 ? ExitCodes.Success : ExitCodes.LoadFailure;
    }
}
