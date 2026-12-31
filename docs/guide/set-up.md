# Set up

Puthukkon finds old C# patterns and rewrites them with modern .NET APIs. It comes as two packages with the same rules. Use one or both.

| Package | Use it to |
|---|---|
| `Acanthus.Puthukkon.Analyzers` | See findings and apply fixes in the editor, and get warnings from `dotnet build` |
| `Acanthus.Puthukkon.Cli` | Scan or fix a whole solution, write reports, and stop new legacy code in CI |

## Add the analyzers to a project

```bash
dotnet add package Acanthus.Puthukkon.Analyzers --prerelease
```

`--prerelease` is needed while only previews are published.

The package is used at build time only. It adds nothing to your application's output and has no dependencies.

| Where | What you need |
|---|---|
| Visual Studio | 2022 version 17.8 or later, or 2026 |
| JetBrains Rider, or VS Code with the C# Dev Kit | A version that runs Roslyn analyzers from packages |
| `dotnet build` | .NET SDK 8.0.100 or later |
| Your project | C#, from .NET Framework 4.7.2 to .NET 10, with `PackageReference` |

## See the first findings

Build the project, or open a file in the editor:

```
warning PTK012: Thread.Sleep blocks the thread inside an async method; use await Task.Delay
```

`dotnet build` prints only the rules with Warning severity. Most rules are suggestions or hints: you see those in the editor and in the reports of the command line tool. [Turn rules on and off](turn-rules-on-and-off.md) shows how to raise a rule to a warning.

## Install the command line tool

You need the .NET 10 SDK.

```bash
dotnet tool install -g Acanthus.Puthukkon.Cli --prerelease
dotnet restore MySolution.sln
puthukkon scan MySolution.sln
```

The scan changes nothing. It lists the findings and ends with a score for each project. [Command line](command-line.md) explains the output.

## Next steps

- [Fix code](fix-code.md), one finding or a whole solution at a time
- [Modes](modes.md), to choose how careful the fixes are
- [CI gate](ci-gate.md), to stop new legacy code without cleaning up everything first
