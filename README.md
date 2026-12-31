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

The packages are not published yet (see *Status*). Build them from source:

```bash
dotnet pack src/Puthukkon.Package -c Release -o artifacts
dotnet pack src/Puthukkon.Cli -c Release -o artifacts
```

In the IDE and at build time:

```bash
dotnet add package Acanthus.Puthukkon.Analyzers --prerelease --source ./artifacts
```

```xml
<!-- optional, in the project or Directory.Build.props: conservative | standard (default) | aggressive -->
<PuthukkonMode>aggressive</PuthukkonMode>
```

Turn rules on or off with one `puthukkon.json` next to your solution. It works in Visual Studio, `dotnet build` and the CLI:

```json
{ "excludeRules": ["PTK030", "config"] }
```

Rule IDs or category names; `"rules": [...]` runs only those. See [docs/11-rule-table.md](docs/11-rule-table.md).

On the command line:

```bash
dotnet tool install -g Acanthus.Puthukkon.Cli --prerelease --add-source ./artifacts

puthukkon scan MySolution.sln --report console,html     # findings and modernization score
puthukkon fix MySolution.sln --rules guards --dry-run   # show the diff
puthukkon fix MySolution.sln --rules guards             # fix, build, roll back what does not build
```

As a CI gate that only stops *new* legacy code:

```bash
puthukkon baseline MySolution.sln
puthukkon scan MySolution.sln --baseline .puthukkon-baseline.json --fail-on new
```

Ready-made pipelines: [GitHub Actions](docs/ci/github-actions.yml), [Azure Pipelines](docs/ci/azure-pipelines.yml).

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
| [docs/09-local-setup.md](docs/09-local-setup.md) | Set up, build, test and run Puthukkon locally |
| [docs/10-how-it-works.md](docs/10-how-it-works.md) | End-to-end walkthrough: from legacy code to finding, fix, report and CI gate |
| [docs/11-rule-table.md](docs/11-rule-table.md) | `rules.json`, rule tiers, and turning rules on and off with `puthukkon.json` |
| [docs/rules/](docs/rules/) | One page per rule: why, what is flagged, limits of the fix |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Building, testing and adding rules |
| [docs/adr/](docs/adr/) | Architecture decision records |

## Status

All 147 rules in [RULES.md](RULES.md) and the CLI are implemented and tested; 47 rules have a code fix, the others are hints. Nothing is published yet; the first release on nuget.org is being prepared, and the pilot on real solutions is still to do. Progress: [backlog](docs/08-backlog.md).

## License

[MIT](LICENSE)
