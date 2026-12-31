# Changelog

All notable changes to this project are documented here. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), versioning: [SemVer](https://semver.org/).

## [Unreleased]

### Added
- MIT licence. Releases are published on nuget.org as `Acanthus.Puthukkon.Analyzers` and `Acanthus.Puthukkon.Cli`.
- `puthukkon.json` now turns rules on and off in Visual Studio and `dotnet build` too, not only in the CLI: `"rules"` and `"excludeRules"` take rule IDs or categories. The package finds the nearest `puthukkon.json` above each project (MSBuild property `PuthukkonConfigFile`, `none` to turn off). JSON schemas for `puthukkon.json` and `rules.json` in `docs/schemas`.
- Rule table ([docs/11-rule-table.md](docs/11-rule-table.md), ADR-0007): `src/Puthukkon.Core/rules.json` lists every rule with its tier and where its code lives, and replaces the list in `RuleCatalog.cs`. 21 rules that only report the use of an API (PTK034, PTK065, PTK072, PTK073, PTK081, PTK100, PTK101, PTK105, PTK106, PTK110, PTK111, PTK130, PTK132, PTK150, PTK151, PTK171, PTK213, PTK214, PTK221, PTK222, PTK244) are now defined in `rules.json`, and 12 rules (PTK003, PTK009, PTK015, PTK035, PTK064, PTK070, PTK112, PTK142, PTK143, PTK155, PTK158, PTK241) are built from shared, separately tested checks; one `TableRulesAnalyzer` runs them. 11 more rules (PTK006, PTK046, PTK087, PTK114, PTK140, PTK141, PTK210, PTK211, PTK212, PTK216, PTK217) are defined in `rules.json` with the new filters `skipObsolete`, `onlyIfTypeExists` and `addPackage`. Their behaviour is unchanged.
- 25 rules (PTK001–PTK091) with code fixes for 14 of them; see [docs/rules](docs/rules).
- 122 more rules at Suggestion or Info severity, 33 of them with a code fix: ASP.NET, dependency injection, caching, exceptions and threading (34), WPF, Entity Framework, data access and logging libraries (19), .NET 10 upgrade readiness (27), modern APIs, performance, testing, security and file I/O (42). PTK109 and PTK191 are off by default.
- `Acanthus.Puthukkon.Analyzers` package. The MSBuild property `PuthukkonMode` selects `conservative`, `standard` or `aggressive`.
- `puthukkon` command line tool: `scan`, `fix`, `report`, `score`, `rules`, `baseline` and `init`, with console, JSON, SARIF and HTML reports.
- CI gate for new findings, with pipeline templates for GitHub Actions and Azure Pipelines.
- Sample solutions, end-to-end tests, benchmarks and CI workflows.
- Project plan: vision, architecture, rules catalog (25 rules), rule authoring guide, CLI spec, testing strategy, packaging & release, roadmap, backlog, ADR-0001…0004.
- RULES.md: full list of rules grouped into 7 delivery batches, plus patterns dropped because built-in analyzers already cover them.
