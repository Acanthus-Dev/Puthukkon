# Changelog

All notable changes to this project are documented here. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), versioning: [SemVer](https://semver.org/).

## [Unreleased]

## 0.1.0-preview.1 (2026-12-31)

The first preview of Puthukkon, with 147 rules that find old C# patterns and 47 automatic fixes.

### Added
- `Acanthus.Puthukkon.Analyzers`: analyzers and code fixes for the editor and `dotnet build`, in projects from .NET Framework 4.7.2 to .NET 10.
- `Acanthus.Puthukkon.Cli`: the command line tool `puthukkon` with `scan`, `fix`, `report`, `score`, `rules`, `baseline` and `init`.
- Rules for HTTP, async, guards, configuration, WPF/MVVM, JSON, data access, logging, concurrency, dependency injection, caching, ASP.NET, language features, performance, testing, security, file I/O, exceptions and .NET 10 upgrades. Every rule has a page in [docs/rules](docs/rules). [PTK109](docs/rules/PTK109.md) and [PTK191](docs/rules/PTK191.md) are off by default.
- Three modes, `conservative`, `standard` and `aggressive`, that decide which fixes are offered. See [Modes](docs/guide/modes.md).
- `puthukkon.json` turns rules on and off in the editor, the build and the command line tool. See [Turn rules on and off](docs/guide/turn-rules-on-and-off.md).
- Reports for the console and as JSON, SARIF and HTML, with a modernization score.
- A gate that fails a build only for new findings, with templates for GitHub Actions and Azure Pipelines. See [CI gate](docs/guide/ci-gate.md).
- A user guide in [docs/guide](docs/guide).
