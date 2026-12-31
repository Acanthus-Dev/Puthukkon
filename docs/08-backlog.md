# 08 — Backlog (ordered tasks for Claude Code)

Work top to bottom. One task = one branch = one PR. Tick when the CLAUDE.md "Definition of done" is met.

## M0 — Foundation

- [x] **T-001** Repo scaffolding: `.gitignore` (VisualStudio template), `.editorconfig`, `global.json` (pin .NET 10 SDK), `Directory.Build.props` (LangVersion latest, Nullable, TreatWarningsAsErrors for src, Deterministic, SourceLink), `Directory.Packages.props` (central package management), `Puthukkon.slnx`.
- [x] **T-002** Create projects per `docs/01-architecture.md` (Core, Analyzers, CodeFixes, Package, Cli, Analyzers.Tests, Cli.Tests). Analyzer projects: `netstandard2.0`, `EnforceExtendedAnalyzerRules`, `Microsoft.CodeAnalysis.Analyzers`, Roslyn pinned per architecture "Roslyn version policy".
- [x] **T-003** `Puthukkon.Core`: `RuleMetadata`, `Categories`, `HelpLinks`, `CompilationCapabilities` (type/member/lang-version queries, cached), `PuthukkonOptions` (editorconfig keys incl. `puthukkon.mode`). Unit tests.
- [x] **T-004** `Puthukkon.Package`: pack layout, `build/` + `buildTransitive/` props, README/icon. Add a CI step that unzips the nupkg and asserts the three DLLs are under `analyzers/dotnet/cs/` and nothing under `lib/`.
- [x] **T-005** Test harness: verifier wrappers, `TestPackages` (pinned package identities), reference-assembly presets (net472, net472+packages, net8, net10). Smoke test with a throwaway `PTK000` analyzer.
- [x] **T-006** Samples: `Legacy472.WebApi`, `Legacy472.Wpf`, `Modern10.WebApi`, `Modern10.Wpf`, `Clean10` with legacy patterns for every MVP rule (and none in Clean10). Each sample has a small test project.
- [x] **T-007** CI pipeline (GitHub Actions; Azure Pipelines YAML alongside if needed): build-test (ubuntu), windows-e2e, pack. Remove `PTK000`.

## M1 — MVP rules

For each: analyzer + fix (where applicable) + 9-test matrix + `docs/rules/PTKnnn.md` + catalog status + AnalyzerReleases + CHANGELOG.

- [x] **T-101** PTK020 ThrowIfNull *(simplest — establishes the pattern; do first)*
- [x] **T-102** PTK021 ThrowIfNullOrEmpty / ThrowIfNullOrWhiteSpace
- [x] **T-103** PTK011 async void → async Task
- [x] **T-104** PTK001 GetFromJsonAsync / ReadFromJsonAsync (multi-statement pattern helper in Core; custom FixAllProvider if BatchFixer conflicts)
- [x] **T-105** PTK002 PostAsJsonAsync / PutAsJsonAsync / PatchAsJsonAsync
- [x] **T-106** PTK003 new HttpClient per call (hint)
- [x] **T-107** PTK010 sync-over-async (conservative/standard behaviour per catalog)
- [x] **T-108** PTK030 ConfigurationManager.AppSettings (hint, key grouping in properties for CLI)
- [x] **T-109** PTK040 [ObservableProperty] (field style + partial-property style via option)
- [x] **T-110** PTK041 [RelayCommand] (sync, async, CanExecute)
- [ ] **T-111** E2E run on all samples; fix false positives; release `v0.1.0-preview.1`. *(Done except the release: trusted publishing is set up, the tag is still to be pushed.)*

## M2 — CLI

- [x] **T-201** CLI skeleton: System.CommandLine, Spectre.Console, MSBuildLocator, workspace loading + failure reporting.
- [x] **T-202** `scan` + console report + filters (`--rules`, `--project`, `--exclude`, `--severity`, `--mode`).
- [x] **T-203** JSON report + schema `docs/schemas/report.v1.json` + Verify snapshots.
- [x] **T-204** SARIF 2.1.0 writer + schema validation test.
- [x] **T-205** HTML report (single self-contained file).
- [x] **T-206** Modernization score + `score` command + `--compare`.
- [x] **T-207** `fix` with `--dry-run` diff, `--verify-build` rollback, dirty-tree guard.
- [x] **T-208** `baseline` + `--fail-on new|any` + exit codes.
- [x] **T-209** `rules`, `report`, `init` commands.
- [ ] **T-210** CI templates (`docs/ci/azure-pipelines.yml`, `docs/ci/github-actions.yml`); release `v0.2.0-preview.1`. *(Done except the release, which waits for the trusted publishing policy on nuget.org.)*

## M3 — Rule expansion

- [x] **T-301** PTK012 Thread.Sleep in async
- [x] **T-302** PTK013 Task.Factory.StartNew
- [x] **T-303** PTK022 range guards
- [x] **T-304** PTK004 WebClient/HttpWebRequest (net4x only)
- [x] **T-305** PTK005 retry loops
- [x] **T-306** PTK031 ConnectionStrings
- [x] **T-307** PTK042 custom ViewModelBase
- [x] **T-308** PTK070 Console/Debug logging
- [x] **T-309** PTK071 structured log templates
- [x] **T-310** PTK080 hand-rolled caches
- [ ] **T-311** Benchmarks project + budget check; release `v0.3.0-preview.1`. *(Done except the release, which waits for the trusted publishing policy on nuget.org.)*

## M4 — 1.0

- [x] **T-401** PTK050 Newtonsoft → STJ (opt-in fix)
- [x] **T-402** PTK060 ADO.NET mapping hint
- [x] **T-403** PTK061 concatenated SQL
- [x] **T-404** PTK090 DTO → record
- [x] **T-405** PTK091 TimeProvider
- [ ] **T-406** Pilot on real solutions; triage feedback into fixes *(Later, by the project lead.)*
- [ ] **T-407** Docs polish, CONTRIBUTING, SECURITY, signing; release `v1.0.0`. *(Done except the release, which waits for the trusted publishing policy on nuget.org. No own signing certificate: Q10.)*

## Rule batches 4–7

Rule lists, dropped candidates and differences from the plan: [RULES.md](../RULES.md).

- [x] **T-500** Batch 4 (v1.0) — 34 rules *(PTK084 dropped: IDE0330)*
- [x] **T-600** Batch 5 (v1.0) — 19 rules *(PTK048 dropped: CA1507)*
- [x] **T-700** Batch 6 (v1.0) — 27 rules
- [x] **T-800** Batch 7 (v1.0) — 42 rules *(PTK173 dropped: CA1846)*

## Rule table (ADR-0007)

Design and current state: [11-rule-table.md](11-rule-table.md). Each move keeps the rule's test cases unchanged; only the test base class changes.

- [x] **T-900** `rules.json` replaces the list in `RuleCatalog.cs`; every rule gets a tier. `TableRulesAnalyzer` runs Tier 1 rules from `rules.json` (21 moved) and Tier 2 rules from `CheckRules.cs` (PTK009 pilot). `puthukkon.json` `rules` / `excludeRules` work in Visual Studio and the build. Schemas for both files.
- [ ] **T-901** Review the script-made tiers of the Tier 2 and Tier 3 rules (first pass: 48 / 44) and correct `rules.json`. *(Tier 2 reviewed during T-903: PTK004 → Tier 1b, PTK086 → Tier 3. Tier 3 still to review.)*
- [x] **T-902** Tier 1b: add the filters most `UsageAnalyzer` rules use (e.g. "replacement type exists", "add package X" note, `SkipObsolete`) as optional keys in `rules.json`, then move those rules. *(Q13 decided: `skipObsolete`, `onlyIfTypeExists`, `addPackage`. 11 rules moved: PTK006, PTK046, PTK087, PTK114, PTK140, PTK141, PTK210, PTK211, PTK212, PTK216, PTK217. The other 24 Tier 1b rules have a filter in code, a fix or output the engine would change; reasons in 11-rule-table.md.)*
- [x] **T-903** Tier 2, area by area: move the rules that shared checks carry into `CheckRules.cs`, turning their private helpers into shared checks with their own tests. *(12 rules moved: PTK003, PTK009, PTK015, PTK035, PTK064, PTK070, PTK112, PTK142, PTK143, PTK155, PTK158, PTK241. The other 34 Tier 2 rules were reviewed and keep their class; reasons in 11-rule-table.md. Builder gained `Rule.OnSymbol`, `OnlyIf`, `RequiresEntityFramework`.)*
- [ ] **T-904** Benchmark the table analyzer against the per-class analyzers before and after T-903 (budget in `01-architecture.md`). *(The nightly budget check fails since the rules were merged into one analyzer: `TableRulesAnalyzer` runs 44 rules and takes about 3.6%, the limit is 2% per analyzer.)*

## Open decisions (owner: project lead)

See `docs/open-questions.md`.
