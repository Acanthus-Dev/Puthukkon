# ADR-0001: Roslyn analyzers + code fixes as the core engine

- Status: Proposed
- Date: 2026-12-21

## Context

We need to detect legacy C# patterns and rewrite them. Options: regex/text scanning, a custom parser, Roslyn analyzers/code fixes, or an AI-driven tool.

## Decision

Use Roslyn `DiagnosticAnalyzer` + `CodeFixProvider`. Ship them in a NuGet analyzer package, and host the same assemblies in a CLI via `MSBuildWorkspace`.

## Consequences

- ✅ Full semantic model: match on symbols, not text → few false positives.
- ✅ Native IDE experience (squiggles, light bulb, fix-all) in VS, Rider, VS Code; build-time warnings; works in CI.
- ✅ Deterministic and offline.
- ⚠️ Analyzer assemblies must target netstandard2.0 and a conservative Roslyn version (ADR-0002).
- ⚠️ Cross-file rewrites are limited in the IDE; deferred to CLI (v2).
- ❌ Rejected regex/text: too fragile. Rejected AI: non-deterministic, licence cost, not a CI gate.
