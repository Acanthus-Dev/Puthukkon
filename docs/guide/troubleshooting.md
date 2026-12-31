# Troubleshooting

Find the symptom you see, then try the steps below it.

## The build shows no findings

1. `dotnet build` prints warnings only. Look in the editor, run `puthukkon scan`, or [raise the severity](turn-rules-on-and-off.md#change-the-severity) of a rule.
2. A project that is already up to date is not compiled again. Run `dotnet build --no-incremental`.
3. Look for a `puthukkon.json` in the folders above the project. It may turn the rule off.
4. The project may not have the API that the rule recommends. The rule page lists it under "Requires".

## There is no light bulb

Read the end of the message. It says why there is no fix, or which package to add. If the rule page says "No (hint only)", the rule never has a fix.

## The mode has no effect

`puthukkon.mode` in `.editorconfig` wins over the property `PuthukkonMode`. `puthukkon init` writes that line.

## Exit code 3: the solution could not be loaded

- Run `dotnet restore` for the same solution, then scan again.
- Add `--verbose` to see the messages from MSBuild.
- Old project formats need Windows and Visual Studio Build Tools. See [.NET Framework projects](net-framework-projects.md).
- WPF and Windows Forms projects on Linux or macOS need the property `EnableWindowsTargeting` set to `true`, for the restore and for the scan.

## `fix` stops because of uncommitted changes

Commit or stash your work first. Untracked files count too: add `puthukkon-report/` to `.gitignore` if you write reports. `--allow-dirty` skips the check.

## Exit code 4: the fix was rolled back

The new code did not build, so the tool restored the files of the projects that failed. Please [open an issue](https://github.com/Acanthus-Dev/Puthukkon/issues) with the output and the code before the fix.

## `puthukkon` is not found

Open a new terminal. If that does not help, add the folder for global tools to `PATH`: `%USERPROFILE%\.dotnet\tools` on Windows, or `~/.dotnet/tools` on Linux and macOS.

## `NU1103`, or no stable version is found

Only previews are published so far. Add `--prerelease` to the install command.
