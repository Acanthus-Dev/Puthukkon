# ADR-0003: Framework-aware rules via compilation capabilities

- Status: Proposed
- Date: 2026-12-21

## Context

The same pattern has different modern replacements depending on what the project can use (e.g. `ThrowIfNull` needs net6+, `GetFromJsonAsync` needs net5+ or a NuGet package on net472). Suggesting an unavailable API breaks trust and the build.

## Decision

Rules never check target framework monikers directly. They query **`CompilationCapabilities`**, which inspects the actual `Compilation` for the required types/members and the C# language version. Each rule declares its requirements in `RuleMetadata` and its "if unavailable" behaviour in the catalog (silent, or info diagnostic suggesting the package to add).

## Consequences

- ✅ Correct for multi-targeting, polyfill packages and custom builds.
- ✅ Package-based enablement on .NET Framework works automatically.
- ⚠️ Capabilities must be computed once per compilation (compilation-start action) to stay fast.
