# 01 — Architecture

## Overview

```
                ┌──────────────────────────────┐
                │   Puthukkon.Core (ns2.0)     │  capabilities, syntax helpers,
                │                              │  config reader, rule metadata
                └──────────────┬───────────────┘
                     ┌─────────┴──────────┐
        ┌────────────▼──────────┐  ┌──────▼─────────────────┐
        │ Puthukkon.Analyzers   │  │ Puthukkon.CodeFixes    │
        │ (ns2.0)               │  │ (ns2.0)                │
        │ DiagnosticAnalyzer x N│  │ CodeFixProvider x N    │
        └────────────┬──────────┘  └──────┬─────────────────┘
                     └─────────┬──────────┘
              ┌────────────────┴─────────────────┐
   ┌──────────▼───────────┐          ┌───────────▼────────────┐
   │ Puthukkon.Package    │          │ Puthukkon.Cli (net10)  │
   │ NuGet: analyzers/    │          │ MSBuildWorkspace →     │
   │ dotnet/cs/*.dll      │          │ run analyzers → apply  │
   │ (IDE + build)        │          │ fixes → reports        │
   └──────────────────────┘          └────────────────────────┘
```

One rules engine, two front ends. The CLI loads the **same analyzer and code-fix assemblies** as the NuGet package, so IDE, build and CLI always agree.

## Components

### Puthukkon.Core (netstandard2.0)

Shared, dependency-light helpers. Packed inside the analyzer NuGet (not a separate package).

- **`CompilationCapabilities`** — computed once per compilation in `RegisterCompilationStartAction`. Answers questions like:
  - `HasType("System.Net.Http.Json.HttpClientJsonExtensions")`
  - `HasMember("System.ArgumentNullException", "ThrowIfNull")`
  - `HasType("CommunityToolkit.Mvvm.ComponentModel.ObservablePropertyAttribute")`
  - `LanguageVersion >= CSharp9` (records), etc.
  
  Rules declare their requirements; if unmet, the rule either stays silent or reports its "prerequisite missing" info variant (see catalog column *If unavailable*).
- **`PuthukkonOptions`** — reads `.editorconfig` / `.globalconfig` keys via `AnalyzerConfigOptionsProvider`:
  - `dotnet_diagnostic.PTK001.severity = warning` (standard Roslyn)
  - `puthukkon.http.prefer_factory = true`
  - `puthukkon.json.target = system_text_json | keep_newtonsoft`
  - `puthukkon.mode = conservative | standard | aggressive` (controls which "behaviour-note" rules are enabled)
- **Pattern helpers** — matching common shapes: "await X.GetAsync → EnsureSuccess → ReadAsStringAsync → Deserialize" chains across consecutive statements; null-guard `if` statements; property-with-backing-field-and-OnPropertyChanged.
- **`RuleMetadata` / `RuleCatalog`** — ID, category, default severity, fix kind, requirement, tier, implementation, help URL. Read from the embedded [`rules.json`](../src/Puthukkon.Core/rules.json): the single source of truth used by analyzers, fixes and the CLI report ([11-rule-table.md](11-rule-table.md)).
- **`RuleSwitches`** — `rules` / `excludeRules` from the user's `puthukkon.json`, passed in as an `AdditionalFiles` item. Every analyzer checks it before registering anything.

### Puthukkon.Analyzers (netstandard2.0)

- Tier 3 rules, and Tier 1b / Tier 2 rules whose logic no table entry can carry: one `DiagnosticAnalyzer` class per rule, derived from `PuthukkonAnalyzer`.
- Tier 1 rules (listed with their APIs in `rules.json`), Tier 1b rules whose filters are `skipObsolete`, `onlyIfTypeExists` or `addPackage` (also in `rules.json`) and Tier 2 rules (declared in `Table/CheckRules.cs` from shared checks) have no class: one `TableRulesAnalyzer` reports them all. See [11-rule-table.md](11-rule-table.md) and ADR-0007.
- Prefer `RegisterOperationAction` (semantic) over syntax-only matching to avoid false positives from same-named methods.
- Diagnostics carry `Properties` (an `ImmutableDictionary<string,string>`) with data the fix needs, e.g. the captured variable names, so the fix doesn't re-analyze.
- Ships `AnalyzerReleases.Shipped.md` / `Unshipped.md` (required by RS2008).

### Puthukkon.CodeFixes (netstandard2.0)

- One `CodeFixProvider` per fixable rule.
- Uses `SyntaxGenerator` where possible (language-agnostic, future-proof), `SyntaxFactory` where needed.
- All fixes derive from `PuthukkonCodeFixProvider`, which applies all findings of a rule in one document at once. Single fix, fix-all and the CLI share that path (ADR-0005).
- Usings are added and trimmed by the base class; new nodes carry `Simplifier.Annotation` and `Formatter.Annotation`.
- Equivalence key: the rule ID.

### Puthukkon.Package

- `IncludeBuildOutput=false`, `DevelopmentDependency=true`, `SuppressDependenciesWhenPacking=true`.
- Places `Puthukkon.Analyzers.dll`, `Puthukkon.CodeFixes.dll`, `Puthukkon.Core.dll` under `analyzers/dotnet/cs/`.
- Includes `build/Acanthus.Puthukkon.Analyzers.targets`, which passes the `.globalconfig` for the MSBuild property `PuthukkonMode` (default `standard`) to the compiler. `.editorconfig` wins over it.
- The same targets file adds the nearest `puthukkon.json` above the project as an `AdditionalFiles` item (MSBuild property `PuthukkonConfigFile`, `none` to turn off), so its `rules` / `excludeRules` work in the IDE and the build.
- Includes `tools/install.ps1`-free design (modern PackageReference only).

### Puthukkon.Cli (net10.0, `dotnet tool`)

```
puthukkon scan | fix | report | rules | score | baseline | init
```

Pipeline:

1. `MSBuildWorkspace.OpenSolutionAsync`; Roslyn runs MSBuild in its own process (ADR-0006).
2. For each project: `compilation.WithAnalyzers(puthukkonAnalyzers, options)` → `GetAnalyzerDiagnosticsAsync`.
3. `scan` → aggregate → `IReportWriter` (Console, JSON, SARIF 2.1.0, HTML).
4. `fix` → for each rule and file, `PuthukkonCodeFixProvider.FixDocumentAsync` in memory → write the files (or `--dry-run` → unified diff) → build → roll back what fails.
5. `score` → modernization score (see below).

`System.CommandLine` parses the arguments and `Spectre.Console` writes the console output. The analyzers and fixes come from the CLI's own copy of the assemblies, not from the project's package reference, so its behaviour is pinned to its version.

Full spec: `docs/04-cli-spec.md`.

## Modernization score

Per project: `100 × (1 − weightedFindings / (KLOC × baseline))`, clamped 0–100, where each rule has a weight (warning = 3, suggestion = 1, info = 0.5). KLOC counts lines that are not blank and not generated. Baseline = 50 weighted findings per KLOC, so one warning per 60 lines brings the score to 0. The samples consist of legacy patterns only and score 0 by design; this repository scores 100. The score counts all severities and ignores the baseline file, so it does not move with report filters. Reported per project, per category, and solution-wide, with trend when a previous JSON report is passed (`--compare`).

## Roslyn version policy

Analyzer projects reference the **lowest** `Microsoft.CodeAnalysis.CSharp(.Workspaces)` version that supports every VS/SDK we target, so the package loads everywhere. Starting point: Roslyn 4.8 (VS 2022 17.8 / .NET 8 SDK). Bump only through an ADR. The CLI can use the latest Roslyn because it hosts its own.

## Supported environments

| Host | Support |
|---|---|
| Visual Studio 2022 17.8+ / VS 2026 | ✅ |
| JetBrains Rider | ✅ (Roslyn analyzers supported) |
| VS Code + C# Dev Kit | ✅ |
| `dotnet build` / MSBuild (SDK-style projects) | ✅ |
| Legacy non-SDK `.csproj` (packages.config) | ⚠️ Analyzer works via PackageReference migration or `<Analyzer Include>`; documented workaround |
| CLI on Windows | ✅ all project types |
| CLI on Linux/macOS | ✅ SDK-style projects only |

## Performance budget

- No analyzer may allocate per-node closures in hot paths; cache symbols at compilation start.
- Each analyzer < 2% of compile and analysis time on the benchmark input. `dotnet run --project tests/Puthukkon.Benchmarks -c Release -- --budget` checks it, nightly in CI.
- Whole-project scans run at most once per compilation, and only when there is a finding.
- Multi-statement pattern rules (PTK001, PTK007) run on `OperationBlock` scope, not per-node.

## Security

- No network, no telemetry in analyzers.
- CLI telemetry: none in v1. If ever added — opt-in only, documented, ADR.
- Packages carry the repository signature of nuget.org; CLI and analyzer assemblies strong-named.
