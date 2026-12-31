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
| `Acanthus.Puthukkon.Analyzers` (NuGet) | Roslyn analyzers + code fixes. Squiggles, light-bulb fixes, build warnings. Works in **.NET Framework 4.7.2 → .NET 10** projects. |
| `Acanthus.Puthukkon.Cli` (`dotnet tool`) | `puthukkon scan` / `fix` / `report` across a solution. HTML + SARIF output, CI gate. |

## Quick start

In the IDE and at build time:

```bash
dotnet add package Acanthus.Puthukkon.Analyzers --prerelease
```

```xml
<!-- optional, in the project or Directory.Build.props: conservative | standard (default) | aggressive -->
<PuthukkonMode>aggressive</PuthukkonMode>
```

Turn rules on or off with one `puthukkon.json` next to your solution. It works in Visual Studio, `dotnet build` and the CLI:

```json
{ "excludeRules": ["PTK030", "config"] }
```

Rule IDs or category names; `"rules": [...]` runs only those. See [Turn rules on and off](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/guide/turn-rules-on-and-off.md).

On the command line:

```bash
dotnet tool install -g Acanthus.Puthukkon.Cli --prerelease

puthukkon scan MySolution.sln --report console,html     # findings and modernization score
puthukkon fix MySolution.sln --rules guards --dry-run   # show the diff
puthukkon fix MySolution.sln --rules guards             # fix, build, roll back what does not build
```

As a CI gate that only stops *new* legacy code:

```bash
puthukkon baseline MySolution.sln
puthukkon scan MySolution.sln --baseline .puthukkon-baseline.json --fail-on new
```

Ready-made pipelines: [GitHub Actions](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/ci/github-actions.yml), [Azure Pipelines](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/ci/azure-pipelines.yml).

## Documentation

User guide:

| Doc | Purpose |
|---|---|
| [Set up](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/guide/set-up.md) | Install the packages and see the first findings |
| [Fix code](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/guide/fix-code.md) | Apply fixes in the editor or across a solution |
| [Turn rules on and off](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/guide/turn-rules-on-and-off.md) | `puthukkon.json`, severities and suppressions |
| [Modes](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/guide/modes.md) | How careful the fixes are |
| [Command line](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/guide/command-line.md) | Scan, report and score |
| [CI gate](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/guide/ci-gate.md) | Stop new legacy code |
| [.NET Framework projects](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/guide/net-framework-projects.md) | What works with which project format |
| [Limits](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/guide/limits.md) | Where Puthukkon does not help |
| [Troubleshooting](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/guide/troubleshooting.md) | Symptoms and fixes |
| [CLI reference](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/04-cli-spec.md) | CLI commands, options, exit codes, report formats |
| [Rule pages](https://github.com/Acanthus-Dev/Puthukkon/tree/main/docs/rules) | One page per rule: why, what is flagged, limits of the fix |
| [RULES.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/RULES.md) | All rules at a glance with before/after examples |

For contributors:

| Doc | Purpose |
|---|---|
| [CLAUDE.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/CLAUDE.md) | Working instructions for Claude Code in this repo |
| [docs/00-vision.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/00-vision.md) | Problem, goals, non-goals, positioning |
| [docs/01-architecture.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/01-architecture.md) | Solution layout, components, data flow |
| [docs/02-rules-catalog.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/02-rules-catalog.md) | Every rule: ID, detection, fix, framework requirements |
| [docs/03-rule-authoring-guide.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/03-rule-authoring-guide.md) | How to add a rule end to end |
| [docs/05-testing-strategy.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/05-testing-strategy.md) | Test layers, fixtures, coverage gates |
| [docs/06-packaging-and-release.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/06-packaging-and-release.md) | NuGet layout, versioning, CI/CD |
| [docs/07-roadmap.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/07-roadmap.md) | Milestones with acceptance criteria |
| [docs/08-backlog.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/08-backlog.md) | Ordered implementation tasks for Claude Code |
| [docs/09-local-setup.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/09-local-setup.md) | Set up, build, test and run Puthukkon locally |
| [docs/10-how-it-works.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/10-how-it-works.md) | End-to-end walkthrough: from legacy code to finding, fix, report and CI gate |
| [docs/11-rule-table.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/11-rule-table.md) | `rules.json`, rule tiers, and turning rules on and off with `puthukkon.json` |
| [CONTRIBUTING.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/CONTRIBUTING.md) | Building, testing and adding rules |
| [docs/adr/](https://github.com/Acanthus-Dev/Puthukkon/tree/main/docs/adr) | Architecture decision records |

## Status

All 147 rules in [RULES.md](https://github.com/Acanthus-Dev/Puthukkon/blob/main/RULES.md) and the CLI are implemented and tested; 47 rules have a code fix, the others are hints. The packages are in preview: they are tested with sample solutions, and the pilot on real solutions is still to do. Progress: [backlog](https://github.com/Acanthus-Dev/Puthukkon/blob/main/docs/08-backlog.md).

## License

[MIT](https://github.com/Acanthus-Dev/Puthukkon/blob/main/LICENSE)
