# Puthukkon (புதுக்கோன்)

> *Pudhu* (new) + *Kōn* (king / master) — "Master of Modernity".

Puthukkon is a free, deterministic, offline **code modernizer for .NET**. It finds old-style C# patterns and rewrites them into modern, idiomatic code — in the IDE as you type, at build time, and across a whole solution from the command line.

```csharp
// Before — flagged by PTK001
var response = await client.GetAsync("ports/123");
response.EnsureSuccessStatusCode();
var json = await response.Content.ReadAsStringAsync();
var port = JsonConvert.DeserializeObject<Port>(json);

// After — one-click fix
var port = await client.GetFromJsonAsync<Port>("ports/123");
```

## Why

Teams lose hours writing and maintaining boilerplate that modern .NET already solves in one line. Existing tools either upgrade whole projects with AI (paid, non-deterministic) or cover only syntax-level style. Puthukkon fills the gap: **pattern-level, framework-aware rewrites** that are free, repeatable, CI-friendly, and extensible with team-specific rules.

## How it ships

| Package | What it does |
|---|---|
| `Puthukkon.Analyzers` (NuGet) | Roslyn analyzers + code fixes. Squiggles, light-bulb fixes, build warnings. Works in **.NET Framework 4.7.2 → .NET 10** projects. |
| `Puthukkon.Cli` (`dotnet tool`) | `puthukkon scan` / `fix` / `report` across a solution. HTML + SARIF output, CI gate. |

## Quick start (planned)

```bash
dotnet add package Puthukkon.Analyzers
dotnet tool install -g Puthukkon.Cli
puthukkon scan MySolution.sln --report html
```

## Documentation

| Doc | Purpose |
|---|---|
| [RULES.md](RULES.md) | All rules at a glance with before/after examples |
| [CLAUDE.md](CLAUDE.md) | Working instructions for Claude Code in this repo |
| [docs/00-vision.md](docs/00-vision.md) | Problem, goals, non-goals, positioning |
| [docs/01-architecture.md](docs/01-architecture.md) | Solution layout, components, data flow |
| [docs/02-rules-catalog.md](docs/02-rules-catalog.md) | Every rule: ID, detection, fix, framework requirements |
| [docs/03-rule-authoring-guide.md](docs/03-rule-authoring-guide.md) | How to add a rule end to end |
| [docs/04-cli-spec.md](docs/04-cli-spec.md) | CLI commands, options, exit codes, report formats |
| [docs/05-testing-strategy.md](docs/05-testing-strategy.md) | Test layers, fixtures, coverage gates |
| [docs/06-packaging-and-release.md](docs/06-packaging-and-release.md) | NuGet layout, versioning, CI/CD |
| [docs/07-roadmap.md](docs/07-roadmap.md) | Milestones with acceptance criteria |
| [docs/08-backlog.md](docs/08-backlog.md) | Ordered implementation tasks for Claude Code |
| [docs/adr/](docs/adr/) | Architecture decision records |

## Status

📐 Planning. No code yet — see the roadmap.
