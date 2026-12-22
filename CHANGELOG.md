# Changelog

All notable changes to this project are documented here. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), versioning: [SemVer](https://semver.org/).

## [Unreleased]

### Added
- 25 rules (PTK001–PTK091) with code fixes for 14 of them; see [docs/rules](docs/rules).
- 122 more rules at Suggestion or Info severity, 33 of them with a code fix: ASP.NET, dependency injection, caching, exceptions and threading (34), WPF, Entity Framework, data access and logging libraries (19), .NET 10 upgrade readiness (27), modern APIs, performance, testing, security and file I/O (42). PTK109 and PTK191 are off by default.
- `Puthukkon.Analyzers` package. The MSBuild property `PuthukkonMode` selects `conservative`, `standard` or `aggressive`.
- `puthukkon` command line tool: `scan`, `fix`, `report`, `score`, `rules`, `baseline` and `init`, with console, JSON, SARIF and HTML reports.
- CI gate for new findings, with pipeline templates for GitHub Actions and Azure Pipelines.
- Sample solutions, end-to-end tests, benchmarks and CI workflows.
- Project plan: vision, architecture, rules catalog (25 rules), rule authoring guide, CLI spec, testing strategy, packaging & release, roadmap, backlog, ADR-0001…0004.
- RULES.md: full list of rules grouped into 7 delivery batches, plus patterns dropped because built-in analyzers already cover them.
