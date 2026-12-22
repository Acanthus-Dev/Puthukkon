# 08 — Backlog (ordered tasks for Claude Code)

Work top to bottom. One task = one branch = one PR. Tick when the CLAUDE.md "Definition of done" is met.

## M0 — Foundation

- [ ] **T-001** Repo scaffolding: `.gitignore` (VisualStudio template), `.editorconfig`, `global.json` (pin .NET 10 SDK), `Directory.Build.props` (LangVersion latest, Nullable, TreatWarningsAsErrors for src, Deterministic, SourceLink), `Directory.Packages.props` (central package management), `Puthukkon.slnx`.
- [ ] **T-002** Create projects per `docs/01-architecture.md` (Core, Analyzers, CodeFixes, Package, Cli, Analyzers.Tests, Cli.Tests). Analyzer projects: `netstandard2.0`, `EnforceExtendedAnalyzerRules`, `Microsoft.CodeAnalysis.Analyzers`, Roslyn pinned per architecture "Roslyn version policy".
- [ ] **T-003** `Puthukkon.Core`: `RuleMetadata`, `Categories`, `HelpLinks`, `CompilationCapabilities` (type/member/lang-version queries, cached), `PuthukkonOptions` (editorconfig keys incl. `puthukkon.mode`). Unit tests.
- [ ] **T-004** `Puthukkon.Package`: pack layout, `build/` + `buildTransitive/` props, README/icon. Add a CI step that unzips the nupkg and asserts the three DLLs are under `analyzers/dotnet/cs/` and nothing under `lib/`.
- [ ] **T-005** Test harness: verifier wrappers, `TestPackages` (pinned package identities), reference-assembly presets (net472, net472+packages, net8, net10). Smoke test with a throwaway `PTK000` analyzer.
- [ ] **T-006** Samples: `Legacy472.WebApi`, `Legacy472.Wpf`, `Modern10.WebApi`, `Modern10.Wpf`, `Clean10` with legacy patterns for every MVP rule (and none in Clean10). Each sample has a small test project.
- [ ] **T-007** CI pipeline (GitHub Actions; Azure Pipelines YAML alongside if needed): build-test (ubuntu), windows-e2e, pack. Remove `PTK000`.

## M1 — MVP rules

For each: analyzer + fix (where applicable) + 9-test matrix + `docs/rules/PTKnnn.md` + catalog status + AnalyzerReleases + CHANGELOG.

- [ ] **T-101** PTK020 ThrowIfNull *(simplest — establishes the pattern; do first)*
- [ ] **T-102** PTK021 ThrowIfNullOrEmpty / ThrowIfNullOrWhiteSpace
- [ ] **T-103** PTK011 async void → async Task
- [ ] **T-104** PTK001 GetFromJsonAsync / ReadFromJsonAsync (multi-statement pattern helper in Core; custom FixAllProvider if BatchFixer conflicts)
- [ ] **T-105** PTK002 PostAsJsonAsync / PutAsJsonAsync / PatchAsJsonAsync
- [ ] **T-106** PTK003 new HttpClient per call (hint)
- [ ] **T-107** PTK010 sync-over-async (conservative/standard behaviour per catalog)
- [ ] **T-108** PTK030 ConfigurationManager.AppSettings (hint, key grouping in properties for CLI)
- [ ] **T-109** PTK040 [ObservableProperty] (field style + partial-property style via option)
- [ ] **T-110** PTK041 [RelayCommand] (sync, async, CanExecute)
- [ ] **T-111** E2E run on all samples; fix false positives; release `v0.1.0-preview.1`.

## M2 — CLI

- [ ] **T-201** CLI skeleton: System.CommandLine, Spectre.Console, MSBuildLocator, workspace loading + failure reporting.
- [ ] **T-202** `scan` + console report + filters (`--rules`, `--project`, `--exclude`, `--severity`, `--mode`).
- [ ] **T-203** JSON report + schema `docs/schemas/report.v1.json` + Verify snapshots.
- [ ] **T-204** SARIF 2.1.0 writer + schema validation test.
- [ ] **T-205** HTML report (single self-contained file).
- [ ] **T-206** Modernization score + `score` command + `--compare`.
- [ ] **T-207** `fix` with `--dry-run` diff, `--verify-build` rollback, dirty-tree guard.
- [ ] **T-208** `baseline` + `--fail-on new|any` + exit codes.
- [ ] **T-209** `rules`, `report`, `init` commands.
- [ ] **T-210** CI templates (`docs/ci/azure-pipelines.yml`, `docs/ci/github-actions.yml`); release `v0.2.0-preview.1`.

## M3 — Rule expansion

- [ ] **T-301** PTK012 Thread.Sleep in async
- [ ] **T-302** PTK013 Task.Factory.StartNew
- [ ] **T-303** PTK022 range guards
- [ ] **T-304** PTK004 WebClient/HttpWebRequest (net4x only)
- [ ] **T-305** PTK005 retry loops
- [ ] **T-306** PTK031 ConnectionStrings
- [ ] **T-307** PTK042 custom ViewModelBase
- [ ] **T-308** PTK070 Console/Debug logging
- [ ] **T-309** PTK071 structured log templates
- [ ] **T-310** PTK080 hand-rolled caches
- [ ] **T-311** Benchmarks project + budget check; release `v0.3.0-preview.1`.

## M4 — 1.0

- [ ] **T-401** PTK050 Newtonsoft → STJ (opt-in fix)
- [ ] **T-402** PTK060 ADO.NET mapping hint
- [ ] **T-403** PTK061 concatenated SQL
- [ ] **T-404** PTK090 DTO → record
- [ ] **T-405** PTK091 TimeProvider
- [ ] **T-406** Pilot on real solutions; triage feedback into fixes
- [ ] **T-407** Docs polish, CONTRIBUTING, SECURITY, signing; release `v1.0.0`.

## Post-1.0 — rule batches 4–7

One task per rule, created when the batch starts. Rule lists: [RULES.md](../RULES.md).

- [ ] **T-500** Batch 4 (v1.1) — 35 rules: write specs in the catalog, run overlap checks, then implement in RULES.md order
- [ ] **T-600** Batch 5 (v1.2) — 20 rules
- [ ] **T-700** Batch 6 (v1.3) — 27 rules
- [ ] **T-800** Batch 7 (v1.4+) — 43 rules

## Open decisions (owner: project lead)

See `docs/open-questions.md`.
