# CLAUDE.md — Working in the Puthukkon repo

Read this file first. Then read `docs/08-backlog.md` to find the next task, and the doc it links to.

## What this project is

Puthukkon is a Roslyn-based .NET code modernizer: analyzers detect legacy C# patterns, code fixes rewrite them to modern equivalents. It ships as a NuGet analyzer package and a `dotnet` CLI tool. Full context: `docs/00-vision.md`, `docs/01-architecture.md`.

## Golden rules

1. **Analyzer and CodeFix projects target `netstandard2.0` only.** Never add a TFM, never reference anything that isn't netstandard2.0-compatible. This is what lets the package run inside .NET Framework 4.7.2 and .NET 10 projects alike, and inside Visual Studio.
2. **Deterministic, no network, no AI.** Analyzers and fixes must give identical output for identical input. No file I/O from analyzers (except `AdditionalFiles` through the Roslyn API), no environment reads, no randomness.
3. **Framework-aware or silent.** A rule must never suggest an API that doesn't exist in the project being analyzed. Check for the target type/method in the `Compilation` (see `CompilationCapabilities` in architecture doc). If missing → no diagnostic, or the "info: add package X" variant defined for that rule.
4. **A fix must compile and preserve behaviour.** If a rewrite can change behaviour (exceptions, null handling, serialization settings), it is either not offered, or offered only with the rule's documented "behaviour note". Never silently change semantics.
5. **Every rule = analyzer + tests first.** No rule merges without the full test matrix in `docs/05-testing-strategy.md` (positive, negative, fix, fix-all, net472 + net10 reference assemblies).
6. **Rule IDs are permanent.** `PTKnnn` IDs are never reused or renumbered. Removed rules are marked deprecated in the catalog.
7. **Don't duplicate built-in analyzers.** Before implementing a rule, check it isn't already covered by `IDExxxx` / `CAxxxx` rules in the .NET SDK. If it is, drop it and note this in the catalog.

## Repo layout

```
src/
  Puthukkon.Analyzers/      netstandard2.0  DiagnosticAnalyzers, descriptors, capabilities
  Puthukkon.CodeFixes/      netstandard2.0  CodeFixProviders, rewriters
  Puthukkon.Package/        packs both into the NuGet (no code)
  Puthukkon.Cli/            net10.0         dotnet tool: scan / fix / report
  Puthukkon.Core/           netstandard2.0  shared helpers used by analyzers & fixes
tests/
  Puthukkon.Analyzers.Tests/   net10.0  xUnit + Microsoft.CodeAnalysis.Testing
  Puthukkon.Cli.Tests/         net10.0
  samples/                     legacy sample solutions (net472 + net10) for end-to-end runs
docs/
```

## Commands

```bash
dotnet restore
dotnet build -c Release            # warnings as errors in src/
dotnet test                         # all tests must pass
dotnet pack src/Puthukkon.Package -c Release -o artifacts
dotnet run --project src/Puthukkon.Cli -- scan tests/samples/Legacy472/Legacy472.sln
dotnet format --verify-no-changes   # style gate
```

Note: loading non-SDK-style .NET Framework projects in the CLI (MSBuildWorkspace) requires Windows + Visual Studio Build Tools. Unit tests do not — they use reference assemblies and run on any OS.

## Coding conventions

- C# `LangVersion` latest in all projects; nullable enabled; `TreatWarningsAsErrors` in `src/`.
- Enable `EnforceExtendedAnalyzerRules` and reference `Microsoft.CodeAnalysis.Analyzers` in analyzer projects; fix every RS-rule warning.
- Every rule has an entry in `src/Puthukkon.Core/rules.json` (metadata, tier, where its code is). Pick the tier first: `docs/11-rule-table.md`.
- Tier 1 rules ("API X is used") have no class: their APIs are listed in `rules.json`. So do Tier 1b rules whose only filters are `skipObsolete`, `onlyIfTypeExists` and `addPackage`. Tier 2 rules are declarations in `Table/CheckRules.cs` built from shared checks. Both are run by `TableRulesAnalyzer`; their tests derive from `TableRuleTests`.
- Other rules: one rule per file pair: `Http/PTK001_ManualJsonDeserializationAnalyzer.cs` and `Http/PTK001_ManualJsonDeserializationCodeFix.cs`.
- All `DiagnosticDescriptor`s live in `Descriptors.cs`; message strings in `Resources.resx`.
- Analyzers: `context.EnableConcurrentExecution()` and `ConfigureGeneratedCodeAnalysis(None)` always. Prefer `RegisterOperationAction` (IOperation) over raw syntax when semantics matter.
- Fixes: build new nodes with `SyntaxFactory`/`SyntaxGenerator`, keep trivia (comments, whitespace), add `using` directives via `ImportAdder`/`Simplifier` annotations, and support `WellKnownFixAllProviders.BatchFixer` unless the rule doc says otherwise.
- Every public type gets XML docs. Every rule gets a help link: `https://acanthuslabs.org/puthukkon/rules/ptknnn/`, built from `docs/rules/PTKnnn.md`.

## Definition of done (per backlog task)

- [ ] Code + tests written; `dotnet build` and `dotnet test` green
- [ ] Rule catalog row updated (status, notes) and `rules.json` entry added or updated
- [ ] `docs/rules/PTKnnn.md` written for new rules (template in authoring guide)
- [ ] `AnalyzerReleases.Unshipped.md` updated
- [ ] CHANGELOG entry
- [ ] Backlog task ticked in `docs/08-backlog.md`

## Workflow

- Work one backlog task at a time, on a branch `feat/<task-id>-short-name`.
- Commit small and often with Conventional Commits (`feat(PTK001): ...`, `test:`, `docs:`).
- If a task is ambiguous or a rule seems unsafe to auto-fix, stop and write the question in `docs/open-questions.md` rather than guessing.
- Never commit secrets, NuGet API keys or `nuget.config` with credentials.
