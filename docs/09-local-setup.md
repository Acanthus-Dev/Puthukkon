# 09 — Local Setup and Running Puthukkon

This guide takes you from a fresh machine to a working Puthukkon development setup: build, test, run the CLI on
the sample solutions, pack the NuGet packages, and try them in a real project. Follow the sections in order the
first time; afterwards use [Quick reference](#13-quick-reference) at the end.

---

## 1. What you are setting up

| Project | Target | What it is |
|---|---|---|
| `src/Puthukkon.Core` | `netstandard2.0` | Shared helpers used by analyzers and fixes |
| `src/Puthukkon.Analyzers` | `netstandard2.0` | Roslyn `DiagnosticAnalyzer`s (the rules) |
| `src/Puthukkon.CodeFixes` | `netstandard2.0` | Roslyn `CodeFixProvider`s |
| `src/Puthukkon.Package` | — | No code; packs the three assemblies above into the `Acanthus.Puthukkon.Analyzers` NuGet |
| `src/Puthukkon.Cli` | `net10.0` | The `puthukkon` dotnet tool: `scan`, `fix`, `report`, `score`, `rules`, `baseline`, `init` |
| `tests/Puthukkon.Analyzers.Tests` | `net10.0` | xUnit v3 rule tests (reference assemblies, any OS) |
| `tests/Puthukkon.Cli.Tests` | `net10.0` | CLI unit, snapshot and end-to-end tests on copies of `tests/samples` |
| `tests/Puthukkon.Benchmarks` | `net10.0` | BenchmarkDotNet performance budget |
| `tests/samples/*` | net472 / net10.0 | Small legacy and modern solutions used by the end-to-end tests |

The solution file is `Puthukkon.slnx` (the new XML solution format) at the repository root.

---

## 2. Prerequisites

### 2.1 Required on every OS

| Tool | Version | Why | Check |
|---|---|---|---|
| **.NET SDK** | **10.0.100 or a later 10.0.x** | `global.json` pins `10.0.100` with `rollForward: latestFeature`, so any 10.0 feature band works; .NET 11 SDKs are **not** picked | `dotnet --list-sdks` |
| **Git** | any recent | Clone; MinVer reads git tags for version numbers; `puthukkon fix` calls `git status` | `git --version` |
| **Internet access** (first run) | — | Restores packages and downloads reference assemblies from nuget.org | — |

> Installing several SDKs side by side is fine. Running `dotnet --version` **inside the repo folder** shows the SDK
> that `global.json` selected — it must start with `10.0.`.

Download the SDK from <https://dotnet.microsoft.com/download/dotnet/10.0>, or:

```powershell
# Windows
winget install Microsoft.DotNet.SDK.10
```

```bash
# macOS
brew install --cask dotnet-sdk
# Linux (Ubuntu example) — or use https://dot.net/v1/dotnet-install.sh --channel 10.0
sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0
```

### 2.2 Optional, depending on what you do

| Tool | Needed for |
|---|---|
| **Windows** | Running the tests of the .NET Framework 4.7.2 sample (`Legacy472`). On Linux/macOS that sample is still built, scanned and fixed — only its tests are skipped. |
| **.NET Framework 4.7.2+ runtime** | Same as above. Already part of Windows 10/11. |
| **Visual Studio 2022 (17.14+) or Build Tools** with the ".NET desktop development" workload | Only for scanning **your own non-SDK-style** (old `.csproj` with `ToolsVersion`) .NET Framework projects with the CLI. The repo's samples are SDK-style and do **not** need it. |
| **Bash** (Git Bash on Windows, WSL, or native) + `unzip` | Running `eng/validate-package.sh` and `eng/smoke-test.sh` |
| **Python 3** | Running `eng/check-coverage.py` (the CI coverage gate) |
| **An IDE**: Visual Studio 2022 17.14+, JetBrains Rider 2025.x, or VS Code with the C# Dev Kit | Editing. The IDE must understand `.slnx` files and .NET 10. |

---

## 3. Get the code

```bash
git clone https://github.com/Acanthus-Dev/Puthukkon.git
cd Puthukkon
```

Clone with full history (the default). If you made a shallow clone, run `git fetch --unshallow --tags` — MinVer
computes the package version from tags; without them every build is `0.1.0-alpha.0.N`, which is harmless locally but
confusing.

### Line endings (Windows)

`.gitattributes` forces `eol=lf` and `.editorconfig` sets `end_of_line = lf`. The repository files are fine with any
setting, **but Git for Windows sets `core.autocrlf=true` system-wide by default**, and that breaks 4 tests in
`Puthukkon.Cli.Tests` (`UnifiedDiffTests.Git_can_apply_it`). Those tests create throwaway git repositories in the temp
folder and run `git apply`, so a setting on this repo alone does not help: git applies the system/global setting and
writes CRLF where the test expects LF.

Check and fix it once per machine:

```bash
git config --show-origin --get-all core.autocrlf    # "file:C:/Program Files/Git/etc/gitconfig  true" = affected
git config --global core.autocrlf false             # the global value overrides the system one
```

If you must keep `autocrlf=true` globally, override it for the test run only:

```powershell
# PowerShell
$env:GIT_CONFIG_COUNT = "1"; $env:GIT_CONFIG_KEY_0 = "core.autocrlf"; $env:GIT_CONFIG_VALUE_0 = "false"
dotnet test
```

```bash
# Git Bash
GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=core.autocrlf GIT_CONFIG_VALUE_0=false dotnet test
```

Linux and macOS are not affected.

---

## 4. Optional environment settings

None are required. These keep output quiet and match CI:

```powershell
# PowerShell (current session)
$env:DOTNET_NOLOGO = "true"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "true"
$env:TESTINGPLATFORM_TELEMETRY_OPTOUT = "true"
$env:DiffEngine_Disabled = "true"   # stops Verify from opening a diff tool when a snapshot test fails
```

```bash
# bash / zsh
export DOTNET_NOLOGO=true DOTNET_CLI_TELEMETRY_OPTOUT=true TESTINGPLATFORM_TELEMETRY_OPTOUT=true DiffEngine_Disabled=true
```

No secrets, API keys or `nuget.config` are needed to build or test. **Never commit a `nuget.config` that contains
credentials.**

---

## 5. Restore and build

From the repository root:

```bash
dotnet restore
dotnet build -c Release
```

What to expect:

- `TreatWarningsAsErrors` is on for everything in `src/`, and `EnforceCodeStyleInBuild` is on — a style warning breaks
  the build. Fix it, don't suppress it.
- Assemblies in `src/` are strong-named with `eng/Puthukkon.snk` (committed on purpose; strong naming is not a security
  boundary).
- Central package management: all package versions live in `Directory.Packages.props`. Do not put `Version=` on a
  `PackageReference` in a project file.
- `Debug` builds (`dotnet build` without `-c`) work too; CI uses `Release`.

Build a single project when you only touch one area:

```bash
dotnet build src/Puthukkon.Analyzers -c Release
```

---

## 6. Run the tests

The test projects use **xUnit v3 on Microsoft.Testing.Platform** (`global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`).
That changes the `dotnet test` syntax: use `--project`, and test filters go after the project.

```bash
dotnet test                                              # everything, about a minute after the first run
dotnet test -c Release --no-build                        # reuse the Release build from step 5
dotnet test --project tests/Puthukkon.Analyzers.Tests    # rules only — fast, any OS
dotnet test --project tests/Puthukkon.Cli.Tests          # CLI + end-to-end (runs real builds of the samples)
```

Run a subset (xUnit v3 filter options):

```bash
dotnet test --project tests/Puthukkon.Analyzers.Tests --filter-class "*PTK001*"
dotnet test --project tests/Puthukkon.Analyzers.Tests --filter-method "*Fixes*"
```

You can also run the test project directly, since it is an executable:

```bash
dotnet run --project tests/Puthukkon.Analyzers.Tests -- --help
```

### Things to know about the tests

- **First run is slow**: `Microsoft.CodeAnalysis.Testing` downloads the net472 and net10.0 reference assemblies from
  nuget.org into the NuGet cache. Later runs are offline.
- **`RuleConsistencyTests`** fail when `src/Puthukkon.Core/rules.json`, the rule catalog (`docs/02-rules-catalog.md`),
  `Descriptors.cs`, `docs/rules/PTKnnn.md` and `AnalyzerReleases.Unshipped.md` disagree, or when `rules.json` says a
  rule's code is somewhere it is not. If you add a rule, update all of them ([11-rule-table.md](11-rule-table.md)).
- **End-to-end tests** in `Puthukkon.Cli.Tests` copy `tests/samples` to a temp folder, scan, fix, build and test them.
  The `Legacy472` tests only run on Windows.
- **Snapshot tests** (Verify) compare reports with `tests/Puthukkon.Cli.Tests/Snapshots/*.verified.*`. After an
  *intended* change, review the new `*.received.*` files and rename them to `*.verified.*`. Never commit
  `*.received.*` files.

### Coverage (as CI does it)

CI requires at least 85 % line coverage of `Puthukkon.Core`, `Puthukkon.Analyzers` and `Puthukkon.CodeFixes`:

```bash
dotnet test --project tests/Puthukkon.Analyzers.Tests -c Release --coverlet --coverlet-output-format cobertura \
  --coverlet-include "[Puthukkon.*]*" --coverlet-exclude "[Humanizer]*" --results-directory coverage
python eng/check-coverage.py 85 Puthukkon.Core Puthukkon.Analyzers Puthukkon.CodeFixes
```

(Use `python3` on Linux/macOS. In PowerShell, replace the trailing `\` with a backtick or put the command on one line.)

---

## 7. Style gate

```bash
dotnet format --verify-no-changes     # what CI runs; fails if anything would change
dotnet format                          # fixes formatting in place
```

Run it before every commit. Rules come from `.editorconfig` (file-scoped namespaces, `using` outside the namespace,
braces on new lines, LF line endings, 4-space indent for C#, 2 for XML/JSON/YAML).

---

## 8. Run the CLI from source

You do not need to install anything to run the CLI — `dotnet run` builds and runs it. Everything after `--` goes to
`puthukkon`.

```bash
dotnet run --project src/Puthukkon.Cli -- --help
dotnet run --project src/Puthukkon.Cli -- rules                      # list all rules
dotnet run --project src/Puthukkon.Cli -- rules --format markdown
```

### 8.1 Restore the sample first

The CLI loads projects with MSBuild and **stops with exit code 3 if a project is not restored**. The samples have their
own `global.json` and `Directory.*.props` and import nothing from the repository root, so restore them separately:

```bash
dotnet restore tests/samples/Legacy472/Legacy472.sln
dotnet restore tests/samples/Modern10/Modern10.slnx
dotnet restore tests/samples/Clean10/Clean10.slnx
```

### 8.2 Scan

```bash
# Findings and modernization score in the console
dotnet run --project src/Puthukkon.Cli -- scan tests/samples/Legacy472/Legacy472.sln

# Also write HTML, JSON and SARIF reports to ./puthukkon-report
dotnet run --project src/Puthukkon.Cli -- scan tests/samples/Modern10/Modern10.slnx --report console,html,json,sarif

# Only some rules or categories, only warnings, show MSBuild messages
dotnet run --project src/Puthukkon.Cli -- scan tests/samples/Modern10/Modern10.slnx --rules http,PTK010 --severity warning --verbose

# The clean sample must produce zero findings
dotnet run --project src/Puthukkon.Cli -- scan tests/samples/Clean10/Clean10.slnx
```

Open `puthukkon-report/` to see the HTML report. That folder is the default `--output`; delete it when done, and don't
commit it.

### 8.3 Fix

`fix` changes files, so **work on a copy** of a sample — the samples are deliberately legacy and must stay that way
(see `tests/samples/README.md`).

```bash
# Copy the sample somewhere outside the repo (bash)
cp -r tests/samples/Modern10 ../Modern10-try && cd ../Modern10-try
git init -q && git add -A && git commit -qm init    # fix refuses a dirty git tree unless --allow-dirty

# Preview as a unified diff, change nothing
dotnet run --project ../Puthukkon/src/Puthukkon.Cli -- fix Modern10.slnx --rules guards --dry-run

# Apply; the tool rebuilds and rolls back any project that no longer compiles
dotnet run --project ../Puthukkon/src/Puthukkon.Cli -- fix Modern10.slnx --rules guards
git diff
```

```powershell
# Same copy step in PowerShell
Copy-Item -Recurse tests/samples/Modern10 ../Modern10-try; Set-Location ../Modern10-try
```

`--rules` is required for `fix` — fixes are opt-in per rule or category. Some fixes only run with
`--mode aggressive`, see [Modes](guide/modes.md).

### 8.4 Other commands

```bash
dotnet run --project src/Puthukkon.Cli -- score    tests/samples/Modern10/Modern10.slnx
dotnet run --project src/Puthukkon.Cli -- baseline tests/samples/Modern10/Modern10.slnx   # writes .puthukkon-baseline.json next to the solution
dotnet run --project src/Puthukkon.Cli -- scan     tests/samples/Modern10/Modern10.slnx --baseline tests/samples/Modern10/.puthukkon-baseline.json --fail-on new
dotnet run --project src/Puthukkon.Cli -- report   puthukkon-report/puthukkon-report.json --report html
dotnet run --project src/Puthukkon.Cli -- init     <folder>                                # adds Puthukkon defaults to .editorconfig
```

Delete any baseline file you created inside `tests/samples` afterwards. All options, exit codes and the
`puthukkon.json` config file are described in [04-cli-spec.md](04-cli-spec.md).

### 8.5 Exit codes

| Code | Meaning |
|---|---|
| 0 | Success, gate passed |
| 1 | `--fail-on` gate failed |
| 2 | Invalid arguments |
| 3 | Workspace load failure (missing project, not restored, MSBuild error — rerun with `--verbose`) |
| 4 | Fix verification failed and was rolled back |
| 99 | Unexpected error |

---

## 9. Pack the NuGet packages

```bash
dotnet pack src/Puthukkon.Package -c Release -o artifacts    # -> artifacts/Acanthus.Puthukkon.Analyzers.<version>.nupkg
dotnet pack src/Puthukkon.Cli     -c Release -o artifacts    # -> artifacts/Acanthus.Puthukkon.Cli.<version>.nupkg
```

The version comes from MinVer (git tag `vX.Y.Z`, minimum `0.1`), so untagged builds are pre-releases such as
`0.1.0-alpha.0.42`. That is why the install commands below need `--prerelease`.

`artifacts/` is ignored by git.

### Validate and smoke-test the packages (bash)

```bash
eng/validate-package.sh artifacts/Acanthus.Puthukkon.Analyzers.*.nupkg   # checks the package layout
eng/smoke-test.sh artifacts                                     # installs both packages in a temp project and checks they work
```

On Windows, run these from **Git Bash** (needs `unzip`, which Git for Windows includes) or WSL.

---

## 10. Use your local packages in a real project

### 10.1 The analyzer package

```bash
cd path/to/YourProject
dotnet add package Acanthus.Puthukkon.Analyzers --prerelease --source path/to/Puthukkon/artifacts
dotnet build      # PTKnnn warnings appear in the build output; suggestions only in the IDE
```

Optional, in the project file or `Directory.Build.props`:

```xml
<PropertyGroup>
  <!-- conservative | standard (default) | aggressive -->
  <PuthukkonMode>aggressive</PuthukkonMode>
</PropertyGroup>
```

Per-rule severities go in `.editorconfig` and win over the mode:

```ini
[*.cs]
dotnet_diagnostic.PTK001.severity = warning
```

> **NuGet cache gotcha.** NuGet caches a package by ID and version. If you rebuild the package without a new commit,
> the version stays the same and projects keep using the old copy. Either make a commit (new MinVer height), or clear
> it: `dotnet nuget locals global-packages --clear` (clears everything), or delete only
> `~/.nuget/packages/acanthus.puthukkon.analyzers`.

### 10.2 The CLI as an installed tool

```bash
dotnet tool install -g Acanthus.Puthukkon.Cli --prerelease --add-source path/to/Puthukkon/artifacts
puthukkon --help
puthukkon scan MySolution.sln --report console,html
```

Update or remove it:

```bash
dotnet tool update    -g Acanthus.Puthukkon.Cli --prerelease --add-source path/to/Puthukkon/artifacts
dotnet tool uninstall -g Acanthus.Puthukkon.Cli
```

If `puthukkon` is not found, add the global tools folder to `PATH`: `%USERPROFILE%\.dotnet\tools` on Windows,
`~/.dotnet/tools` on Linux/macOS.

Prefer not to install globally? Use `--tool-path ./tools` and run `./tools/puthukkon`.

### 10.3 Scanning .NET Framework projects

- **SDK-style** net472 projects (like `tests/samples/Legacy472`) work on any OS with only the .NET 10 SDK, as long as
  they reference `Microsoft.NETFramework.ReferenceAssemblies`.
- **Old-style** (non-SDK) projects need **Windows + Visual Studio 2022 or Build Tools** with the .NET desktop workload
  and the .NET Framework 4.7.2 targeting pack, because MSBuild must find the legacy targets. Restore them first
  (`nuget restore` or `msbuild -t:restore`) and scan with `--verbose` if loading fails.

---

## 11. Benchmarks

```bash
dotnet run --project tests/Puthukkon.Benchmarks -c Release -- --budget            # quick check: fails if a rule takes > 2 % of analysis time
dotnet run --project tests/Puthukkon.Benchmarks -c Release -- --filter '*'        # full BenchmarkDotNet run (several minutes)
```

Always use `-c Release`. Results go to `BenchmarkDotNet.Artifacts/` (ignored by git).

---

## 12. IDE setup and debugging

### Visual Studio 2022 (17.14+) / Rider

1. Open `Puthukkon.slnx`.
2. Tests appear in Test Explorer / the Rider unit test window (xUnit v3 via `xunit.runner.visualstudio`).
3. **Debug the CLI**: set `Puthukkon.Cli` as startup project and set the command-line arguments, for example
   `scan ..\..\tests\samples\Modern10\Modern10.slnx` (paths are relative to `src/Puthukkon.Cli`).
4. **Debug a rule**: put a breakpoint in the analyzer or fix and debug the matching test in
   `tests/Puthukkon.Analyzers.Tests`. This is much faster than debugging the analyzer inside another Visual Studio
   instance.

### VS Code

1. Install the **C# Dev Kit** extension; open the repo folder.
2. Run tests from the Testing panel, or `dotnet test` in the terminal.
3. To debug the CLI, create `.vscode/launch.json` (not committed) with a `coreclr` launch of
   `src/Puthukkon.Cli/bin/Debug/net10.0/Puthukkon.Cli.dll` and `args` such as
   `["scan", "${workspaceFolder}/tests/samples/Modern10/Modern10.slnx"]`, after a `dotnet build`.

### Seeing the analyzers live in the IDE

Pack the analyzer package (section 9) and reference it from a scratch project (section 10.1). Reopen the project after
each new package version; IDEs cache loaded analyzer assemblies.

---

## 13. Quick reference

The full local check — what CI runs on Linux, in order:

```bash
dotnet restore
dotnet format --verify-no-changes --no-restore
dotnet build -c Release --no-restore
dotnet test --project tests/Puthukkon.Analyzers.Tests -c Release --no-build
dotnet test --project tests/Puthukkon.Cli.Tests -c Release --no-build
dotnet pack src/Puthukkon.Package -c Release -o artifacts
dotnet pack src/Puthukkon.Cli -c Release -o artifacts
eng/validate-package.sh artifacts/Acanthus.Puthukkon.Analyzers.*.nupkg   # bash
eng/smoke-test.sh artifacts                                     # bash
```

Day-to-day:

| I want to… | Command |
|---|---|
| Build | `dotnet build -c Release` |
| Run all tests | `dotnet test` |
| Run rule tests only | `dotnet test --project tests/Puthukkon.Analyzers.Tests` |
| Run one rule's tests | `dotnet test --project tests/Puthukkon.Analyzers.Tests --filter-class "*PTK001*"` |
| Check formatting | `dotnet format --verify-no-changes` |
| Scan a sample | `dotnet run --project src/Puthukkon.Cli -- scan tests/samples/Modern10/Modern10.slnx` |
| List rules | `dotnet run --project src/Puthukkon.Cli -- rules` |
| Pack | `dotnet pack src/Puthukkon.Package -c Release -o artifacts` |
| Benchmark budget | `dotnet run --project tests/Puthukkon.Benchmarks -c Release -- --budget` |

---

## 14. Troubleshooting

| Symptom | Cause and fix |
|---|---|
| `A compatible .NET SDK was not found` / `Requested SDK version: 10.0.100` | Install a .NET 10 SDK. A .NET 11 SDK alone is not enough because of `global.json`. |
| `dotnet test` complains about unknown arguments, or `--filter` does nothing | The repo uses Microsoft.Testing.Platform: use `dotnet test --project <path>` and `--filter-class` / `--filter-method`, not VSTest-style `--filter "FullyQualifiedName~..."`. |
| Build fails with an `IDExxxx` / `CAxxxx` / `RSxxxx` error | Warnings are errors in `src/`. Fix the code; run `dotnet format` for style issues. |
| 4 failures in `UnifiedDiffTests.Git_can_apply_it` with `Expected: "a\n"  Actual: "a\r\n"` (Windows) | Git's `core.autocrlf=true` (Git for Windows default). Run `git config --global core.autocrlf false`, or see section 3 for a per-run override. |
| `dotnet format --verify-no-changes` fails on files you did not touch | CRLF line endings in your working copy. Set `git config --global core.autocrlf false`, then stash your work and run `git rm --cached -r . && git reset --hard`. |
| CLI exits with code **3** | A project is not restored or could not be loaded. Run `dotnet restore <solution>` and rerun with `--verbose`. For old-style .NET Framework projects, see section 10.3. |
| `fix` refuses to run | The git working tree has uncommitted changes. Commit/stash, or pass `--allow-dirty`. |
| `fix` reports exit code **4** | The rewritten code did not build; the files were rolled back. Rerun with `--dry-run` to see the diff and report it as a bug. |
| Snapshot test fails after an intended change | Review `tests/Puthukkon.Cli.Tests/Snapshots/*.received.*`, rename to `*.verified.*`. |
| A diff tool pops up during tests | Set `DiffEngine_Disabled=true`. |
| `RuleConsistencyTests` fails | Catalog, descriptors, rule page and `AnalyzerReleases.Unshipped.md` disagree — see [03-rule-authoring-guide.md](03-rule-authoring-guide.md). |
| Legacy472 end-to-end tests are skipped | Expected on Linux/macOS; they run only on Windows. |
| Project still uses an old analyzer after re-packing | Same package version is cached — see the NuGet cache note in 10.1. |
| `puthukkon: command not found` after installing the tool | Add `~/.dotnet/tools` (or `%USERPROFILE%\.dotnet\tools`) to `PATH`, then open a new terminal. |
| `eng/*.sh: Permission denied` | `chmod +x eng/*.sh`, or run `bash eng/smoke-test.sh artifacts`. |
| First test run hangs for a while | It is downloading reference assemblies. Check your network/proxy; later runs are offline. |

---

## 15. Next steps

- Architecture: [01-architecture.md](01-architecture.md)
- Adding a rule: [03-rule-authoring-guide.md](03-rule-authoring-guide.md)
- Test matrix: [05-testing-strategy.md](05-testing-strategy.md)
- Packaging and release: [06-packaging-and-release.md](06-packaging-and-release.md)
- What to work on: [08-backlog.md](08-backlog.md)
- Contribution rules and commit style: [CONTRIBUTING.md](../CONTRIBUTING.md)
