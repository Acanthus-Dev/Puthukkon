# ADR-0006: No Microsoft.Build.Locator in the CLI

- Status: Accepted
- Date: 2026-12-22

## Context

The CLI spec asked for `MSBuildLocator.RegisterDefaults()` before any MSBuild type loads. Since Roslyn 4.9, `MSBuildWorkspace` starts a separate build host process that finds and loads MSBuild itself: the .NET SDK's for SDK-style projects, the one from Visual Studio for old .NET Framework projects.

## Decision

The CLI uses `Microsoft.CodeAnalysis.Workspaces.MSBuild` 5.x without `Microsoft.Build.Locator`.

## Consequences

- ✅ No assembly loading rules in the CLI, no version conflicts with the scanned solution's SDK.
- ✅ One run can load both SDK-style and old-format projects on Windows.
- ⚠️ `MSBuildWorkspace` reports many problems only as messages. The CLI therefore checks the result itself: missing projects, missing references and projects that are not restored end with exit code 3, because an incomplete load would look like clean code.
