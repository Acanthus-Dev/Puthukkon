# 04 — CLI Specification

This page lists every command, option and exit code of the `puthukkon` tool. For the common tasks, start with [Command line](guide/command-line.md).

Install it with `dotnet tool install -g Acanthus.Puthukkon.Cli --prerelease`. It needs the .NET 10 SDK.

## Commands

### `puthukkon scan <path>`

Analyze a `.sln`, `.slnx`, `.csproj` or folder and report findings.

| Option | Default | Description |
|---|---|---|
| `--rules <ids>` | all enabled | Comma list, e.g. `PTK001,PTK010` or category `http,async` |
| `--exclude-rules <ids>` | – | |
| `--mode <conservative\|standard\|aggressive>` | from config, else `standard` | |
| `--severity <info\|suggestion\|warning>` | `suggestion` | Minimum severity to report. Info findings are left out by default |
| `--project <glob>` | all | Filter projects |
| `--exclude <glob>` | – | Exclude files/folders (tests, generated) |
| `--report <console\|json\|sarif\|html>` | `console` | Repeatable |
| `--output <dir>` | `./puthukkon-report` | |
| `--compare <json>` | – | Previous JSON report → shows new/fixed/remaining + score trend |
| `--fail-on <none\|new\|any>` | `none` | CI gate (see exit codes) |
| `--baseline <file>` | – | Baseline file; findings in it are ignored (`--fail-on new`) |
| `--configuration`, `--framework` | – | Passed to MSBuild |
| `--verbose` | false | Show all messages from MSBuild while loading |

### `puthukkon fix <path>`

Apply code fixes.

| Option | Default | Description |
|---|---|---|
| `--rules <ids>` | **required** | Fixes are opt-in per rule — never "fix everything" by default |
| `--dry-run` | false | Print unified diff, change nothing |
| `--mode` | from config, else `standard` | Which fixes are offered, see [Modes](guide/modes.md) |
| `--project`, `--exclude`, `--configuration`, `--framework`, `--verbose` | – | Same as for `scan` |
| `--interactive` | false | Confirm each file |
| `--max-files <n>` | – | Change only the first *n* files |
| `--verify-build` | true | Build after fixing; roll back files of any project that fails |

Refuses to run on a dirty git working tree unless `--allow-dirty`.

### `puthukkon report <json>`

Render an existing JSON report into HTML/SARIF/console.

### `puthukkon score <path>`

Print modernization score per project + solution (shortcut for scan with score-only output).

### `puthukkon rules`

List rules: ID, category, title, fix, severity. `--format markdown` and `--format json` print the same with requirements and links.

### `puthukkon baseline <path>`

Write a baseline file (default `.puthukkon-baseline.json` next to the solution) of current findings so a legacy codebase can adopt the CI gate without fixing everything first. Entries are fingerprints of rule, file and flagged code: moving code within a file does not make it new, a second copy does.

`--fail-on new` needs `--baseline` or `--compare`.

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

CLI flags → `puthukkon.json` (optional; next to the solution or in a parent folder up to the repository root) → `.editorconfig`/`.globalconfig` → rule defaults.

`rules` and `excludeRules` in `puthukkon.json` also work in Visual Studio and `dotnet build`: the NuGet package passes the nearest `puthukkon.json` above each project to the analyzers. The other keys are CLI only. Schema: [`docs/schemas/puthukkon.schema.json`](schemas/puthukkon.schema.json). Details: [11-rule-table.md](11-rule-table.md#for-users-turning-rules-on-and-off).

```jsonc
{
  "mode": "standard",                     // conservative | standard | aggressive
  "severity": "suggestion",               // info | suggestion | warning
  "rules": ["http", "PTK010"],            // default: all; also in the IDE and build
  "excludeRules": ["PTK030"],             // also in the IDE and build
  "project": "src/*",
  "exclude": ["**/Migrations/**"],
  "baseline": ".puthukkon-baseline.json", // relative to this file
  "failOn": "new",                        // none | new | any
  "options": { "json.target": "system_text_json" } // other puthukkon.* keys
}
```

Unknown keys are an error, so typos do not go unnoticed.

## CI examples

```yaml
# Azure DevOps
- script: dotnet tool install -g Acanthus.Puthukkon.Cli --prerelease
- script: dotnet restore MySolution.sln
- script: puthukkon scan MySolution.sln --report sarif --baseline .puthukkon-baseline.json --fail-on new
```

```yaml
# GitHub Actions
- run: dotnet tool install -g Acanthus.Puthukkon.Cli --prerelease
- run: dotnet restore
- run: puthukkon scan . --report sarif --output out --fail-on new --baseline .puthukkon-baseline.json
- uses: github/codeql-action/upload-sarif@v3
  with: { sarif_file: out/puthukkon.sarif }
```

## Projects and files

- A project that is missing, has no references or is not restored ends the run with exit code 3 instead of a partial result. `--verbose` shows the messages from MSBuild.
- The tool uses its own copy of the rules, not the analyzer package that a project references. Its results depend only on the version of the tool.
- A multi-targeted project is reported once. A finding is only fixable when every target framework offers the fix.
- A file linked into several projects is reported for the project it lies in.
