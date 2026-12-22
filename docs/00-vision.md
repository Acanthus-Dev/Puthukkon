# 00 — Vision

## Problem

.NET developers spend a large share of their time writing and maintaining **boilerplate**: code whose intent fits in one line but which takes ten because it was written against older APIs, older language versions, or copied from older code.

Typical examples:

- 5 lines to call a REST endpoint and deserialize JSON, where `GetFromJsonAsync` does it in 1.
- 30 lines of `INotifyPropertyChanged` plumbing per WPF view model, where `[ObservableProperty]` generates it.
- Manual `if (x == null) throw new ArgumentNullException(nameof(x))` guards everywhere.
- `.Result` / `.Wait()` sync-over-async calls causing deadlocks and thread starvation.
- `new HttpClient()` per call causing socket exhaustion.

This code is slower to read, review and change, and it keeps spreading because new code is copied from old code.

## Existing landscape

| Tool | Gap |
|---|---|
| .NET Upgrade Assistant | Officially deprecated by Microsoft. |
| GitHub Copilot app modernization | Project/framework-level upgrades driven by AI. Needs a Copilot licence; results are not deterministic; not designed as a CI gate for patterns. |
| Built-in IDE/CA analyzers | Cover language style and some API misuse, but few "old library pattern → new library pattern" rewrites and nothing team-specific. |

## Goal

Make modern .NET the path of least resistance: **detect legacy patterns, explain why, and fix them in one click — or across an entire solution in one command.**

## Product principles

1. **Deterministic** — same input, same output. Safe to run in CI and to bulk-apply.
2. **Free and offline** — no licence, no network, no AI dependency.
3. **Framework-aware** — only suggests what the project can actually use (4.7.2 vs 10).
4. **Behaviour-preserving** — fixes never silently change semantics.
5. **Extensible** — teams can switch rules on/off per repo and (later) add their own rule packs.
6. **Incremental** — works on one file today, a whole estate tomorrow; adopt rule by rule.

## Target users

- Developers maintaining mixed .NET Framework 4.x / modern .NET estates (Web API, WPF, EF, ADO.NET).
- Tech leads who want a measurable "modernization score" and a CI gate that stops new legacy code.
- Teams preparing a framework upgrade who want the code pre-modernized first.

## Goals (v1.0)

- 18+ rules across HTTP, async, guards, config, WPF/MVVM, JSON, data, logging, concurrency, language.
- Analyzer NuGet working in VS 2022/2026, Rider and `dotnet build`, for net472 → net10 projects.
- CLI with `scan`, `fix`, `report` (HTML, SARIF, JSON, console) and a CI gate mode.
- Modernization score per project and solution.

## Non-goals (v1.0)

- Upgrading project files / target frameworks (Copilot modernization covers this).
- VB.NET support.
- AI-generated rewrites.
- Architectural refactors (layering, splitting services).
- Non-C# assets (web.config transforms, XAML rewriting) — XAML may come later.

## Success metrics

- A fix is accepted (not undone) ≥ 90% of the time in pilot teams.
- Zero fixes that break the build across the sample suite.
- Pilot solution: ≥ 30% reduction in flagged legacy patterns within one sprint of adoption.
- Analyzer overhead < 5% of build time on a 100-project solution.
