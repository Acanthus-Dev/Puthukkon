# ADR-0002: netstandard2.0 analyzers and a pinned minimum Roslyn version

- Status: Proposed
- Date: 2026-12-21

## Context

Analyzers run inside the compiler host (VS on .NET Framework, `dotnet build` on .NET). Users have .NET Framework 4.7.2 and .NET 10 projects and various VS versions.

## Decision

- `Puthukkon.Core`, `Puthukkon.Analyzers`, `Puthukkon.CodeFixes` target **netstandard2.0** only.
- Reference `Microsoft.CodeAnalysis.CSharp(.Workspaces)` **4.8.x** (VS 2022 17.8 / .NET 8 SDK) as the minimum. Newer Roslyn APIs used only behind runtime checks or not at all.
- The CLI (net10) may reference the latest Roslyn, since it hosts its own compiler.
- Changing the pin requires a new ADR and a major version bump.

## Consequences

- ✅ One package for all project types and hosts.
- ⚠️ Cannot use newest Roslyn APIs in analyzers; no newer BCL APIs in analyzer code (use polyfills, e.g. `PolySharp`, for language features like `init`/records in analyzer source).
- ⚠️ Pending Q4 (minimum VS version) may raise the pin.
