# 04 — CLI Specification

Package: `Puthukkon.Cli` · Command: `puthukkon` · Target: `net10.0` · Install: `dotnet tool install -g Puthukkon.Cli`

## Commands

### `puthukkon scan <path>`

Analyze a `.sln`, `.slnx`, `.csproj` or folder and report findings.

| Option | Default | Description |
|---|---|---|
| `--rules <ids>` | all enabled | Comma list, e.g. `PTK001,PTK010` or category `http,async` |
| `--exclude-rules <ids>` | – | |
| `--mode <conservative\|standard\|aggressive>` | from config, else `standard` | |
| `--severity <info\|suggestion\|warning>` | `suggestion` | Minimum severity to report |
| `--project <glob>` | all | Filter projects |
| `--exclude <glob>` | – | Exclude files/folders (tests, generated) |
| `--report <console\|json\|sarif\|html>` | `console` | Repeatable |
| `--output <dir>` | `./puthukkon-report` | |
| `--compare <json>` | – | Previous JSON report → shows new/fixed/remaining + score trend |
| `--fail-on <none\|new\|any>` | `none` | CI gate (see exit codes) |
| `--baseline <file>` | – | Baseline file; findings in it are ignored (`--fail-on new`) |
| `--configuration`, `--framework` | – | Passed to MSBuild |

### `puthukkon fix <path>`

Apply code fixes.

| Option | Default | Description |
|---|---|---|
| `--rules <ids>` | **required** | Fixes are opt-in per rule — never "fix everything" by default |
| `--dry-run` | false | Print unified diff, change nothing |
| `--mode` | `standard` | Behaviour-note fixes only run in `aggressive` |
| `--interactive` | false | Confirm each file |
| `--max-files <n>` | – | Safety limit |
| `--verify-build` | true | Build after fixing; roll back files of any project that fails |

Refuses to run on a dirty git working tree unless `--allow-dirty`.

### `puthukkon report <json>`

Render an existing JSON report into HTML/SARIF/console.

### `puthukkon score <path>`

Print modernization score per project + solution (shortcut for scan with score-only output).

### `puthukkon rules`

List rules: ID, category, severity, fixable, requires, status. `--format markdown` regenerates the catalog summary table.

### `puthukkon baseline <path>`

Write a baseline file of current findings so a legacy codebase can adopt the CI gate without fixing everything first.

### `puthukkon init`

Create `.editorconfig` section with Puthukkon defaults and (optionally) add the analyzer package to all projects (`--add-package`).

## Exit codes

| Code | Meaning |
|---|---|
| 0 | Success, gate passed |
| 1 | Gate failed (`--fail-on` triggered) |
| 2 | Invalid arguments |
| 3 | Workspace load failure (MSBuild/projects) |
| 4 | Fix verification failed and rolled back |
| 99 | Unexpected error |

## Reports

- **Console**: grouped by rule, then file; colored; summary + score at end.
- **JSON** (`puthukkon-report.json`): schema versioned (`"schemaVersion": 1`), contains tool version, timestamp, solution, per-project findings `{ruleId, severity, file, line, column, endLine, endColumn, message, fixable}`, scores. Schema file: `docs/schemas/report.v1.json`.
- **SARIF 2.1.0**: for GitHub code scanning / Azure DevOps SARIF viewer.
- **HTML**: single self-contained file: score gauges, findings by category, top files, before/after examples per rule, trend if `--compare`.

## Configuration precedence

CLI flags → `puthukkon.json` (repo root, optional) → `.editorconfig`/`.globalconfig` → rule defaults.

## CI examples

```yaml
# Azure DevOps
- script: dotnet tool install -g Puthukkon.Cli
- script: puthukkon scan MySolution.sln --report sarif --baseline .puthukkon-baseline.json --fail-on new
```

```yaml
# GitHub Actions
- run: dotnet tool install -g Puthukkon.Cli
- run: puthukkon scan . --report sarif --output out --fail-on new --baseline .puthukkon-baseline.json
- uses: github/codeql-action/upload-sarif@v3
  with: { sarif_file: out/puthukkon.sarif }
```

## Implementation notes

- `System.CommandLine` for parsing; `Spectre.Console` for console output.
- `Microsoft.Build.Locator` must be registered before any MSBuild type loads (separate method, `[MethodImpl(NoInlining)]`).
- Load analyzers/fixes from the CLI's own copy of `Puthukkon.Analyzers.dll` / `CodeFixes.dll` (same build as NuGet) — not from the project's package reference — so CLI behaviour is version-pinned.
- Workspace diagnostics (`workspace.WorkspaceFailed`) collected and shown with `--verbose`.
