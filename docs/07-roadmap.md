# 07 — Roadmap

Each milestone ends with a usable, released artifact.

## M0 — Foundation

**Goal:** empty but production-shaped repo that builds, tests and packs.

- Solution + projects per architecture doc; `Directory.Build.props`, central package management, `global.json`.
- `Puthukkon.Core`: `CompilationCapabilities`, `PuthukkonOptions`, `RuleMetadata`, `HelpLinks`.
- Test harness wrappers + reference-assembly matrix.
- CI pipeline (build, test, format, pack).
- Package layout validated (analyzer loads in a sample project and reports a dummy `PTK000` diagnostic — removed at end of M0).

**Acceptance:** `dotnet build/test/pack` green in CI on Linux + Windows; installing the local package into `samples/Modern10.WebApi` and `samples/Legacy472.WebApi` loads the analyzer.

## M1 — MVP rules (v0.1.0-preview)

Rules with full test matrix and rule pages:

| Rule | Fix |
|---|---|
| PTK001 GetFromJsonAsync / ReadFromJsonAsync | ✅ |
| PTK002 PostAsJsonAsync / PutAsJsonAsync | ✅ |
| PTK003 new HttpClient per call | 💡 |
| PTK010 sync-over-async | ⚙️ |
| PTK011 async void | ✅ |
| PTK020 ThrowIfNull | ✅ |
| PTK021 ThrowIfNullOrEmpty/WhiteSpace | ✅ |
| PTK030 ConfigurationManager.AppSettings | 💡 |
| PTK040 [ObservableProperty] | ✅ |
| PTK041 [RelayCommand] | ✅ |

**Acceptance:** all 10 rules ✅ in catalog; E2E samples: fixes build and tests pass; `Clean10` has 0 findings; preview package published to chosen feed.

## M2 — CLI (v0.2.0-preview)

- `scan`, `fix`, `rules`, `score`, `report`, `baseline`, `init`.
- Console, JSON, SARIF, HTML reports; modernization score; `--compare` trends.
- CI gate (`--fail-on new` + baseline).
- Pipeline templates for Azure DevOps and GitHub Actions.

**Acceptance:** CLI runs on all samples (Windows for net472); fix with `--verify-build` rolls back a deliberately broken fix in test; SARIF validated against schema.

## M3 — Rule expansion (v0.3.0-preview)

PTK004, PTK005, PTK012, PTK013, PTK022, PTK031, PTK042, PTK070, PTK071, PTK080.

**Acceptance:** same per-rule gates; analyzer overhead within budget on benchmark solution.

## M4 — Advanced rules & 1.0 hardening (v1.0.0)

- PTK050 (Newtonsoft → STJ, opt-in fix), PTK060, PTK061, PTK090, PTK091.
- Pilot on 2 real internal solutions (e.g. port-location API, a WPF app); fix false positives.
- Docs site (rule pages rendered), CONTRIBUTING, SECURITY, signed packages.

**Acceptance:** pilot fix-acceptance ≥ 90%; 0 known false positives at warning severity; v1.0.0 published.

## Post-1.0 rule batches

The rules of Batches 4–7 in [RULES.md](../RULES.md) are implemented; three of the 125 candidates were dropped because the SDK covers them. They are planned as four releases after v1.0. Each rule goes through the same gates as Batches 1–3: spec in the catalog, built-in overlap check, full test matrix.

| Batch | Release | Theme | Rules |
|---|---|---|---|
| 4 | v1.1 | Web API & services: ASP.NET, DI, caching & Redis, Azure identity, exceptions, threading | 34 |
| 5 | v1.2 | WPF, Entity Framework, data access, logging libraries | 19 |
| 6 | v1.3 | .NET 10 upgrade readiness | 27 |
| 7 | v1.4+ | Modern BCL APIs, performance, testing, security, I/O | 42 |

## Post-1.0 ideas (v2+)

- **Custom rule packs**: teams write rules in separate NuGets on top of `Puthukkon.Core` (public SDK); or simple declarative rules (`puthukkon.rules.json`: "replace call to `X.Old(a)` with `Y.New(a)`").
- **Cross-file fixes in CLI**: PTK003 extract typed HttpClient + DI registration; PTK010 async propagation up the call chain; PTK030 generate options class.
- **XAML rules** (WPF bindings, converters boilerplate).
- **EF6 → EF Core pattern hints**.
- **Framework upgrade prep pack**: "make this net472 code net10-ready" rule set (APIs not available on modern .NET, `AppDomain`, `Remoting`, `BinaryFormatter`).
- **VS extension dashboard**: score, trend, top offenders.
- **Copilot / agent skill** that runs `puthukkon scan` and uses findings as context for larger AI-driven refactors (combines deterministic detection with AI judgment).
