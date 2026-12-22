# ADR-0007: Rule table in `rules.json`, one switch file for users

- Status: Accepted
- Date: 2026-12-22

## Context

Every rule had its own analyzer class, even when the class was one line naming an API (21 rules), and its metadata lived in a hand-written C# list (`RuleCatalog.cs`). Adding a simple rule meant several files of boilerplate. Users could turn rules off in `puthukkon.json`, but only for the CLI; Visual Studio and `dotnet build` needed `.editorconfig`.

The project goal is that Puthukkon stays simple to understand and to use.

## Decision

1. **`src/Puthukkon.Core/rules.json`** lists every rule: metadata, a **tier** (how much logic it needs) and its **implementation** (where its code lives). It is embedded in `Puthukkon.Core.dll` and replaces the list in `RuleCatalog.cs`.
2. **Tier 1 rules** ("API X is used") are defined completely in `rules.json` (`usages`). **Tier 2 rules** (one starting point, a chain of conditions) are short declarations in `CheckRules.cs` built from shared, tested checks. Both are run by one analyzer, `TableRulesAnalyzer`. Tier 1b and Tier 3 rules keep their own classes.
3. **`puthukkon.json`** (`rules`, `excludeRules`) turns rules on and off in the CLI, Visual Studio and the build. The package passes it to the compiler as an `AdditionalFiles` item. The CLI ignores that copy, because it already merges the file with its command line.
4. Not done: user-defined rules (rule IDs must be known when the analyzer loads; BannedApiAnalyzers covers it), rule logic as text or expressions loaded at runtime (no compile checks, a code-execution risk in the IDE, most logic does not fit expression trees), and descriptors built from JSON (release tracking needs literal descriptors).

The first change moves the 21 Tier 1 rules and PTK009 (Tier 2 pilot). Other rules move area by area.

Update (T-902, Q13): `rules.json` also carries three filters, `skipObsolete`, `onlyIfTypeExists` and `addPackage`, so Tier 1b rules that need nothing else are defined there too (11 rules). Filters that need code ("only in loops", "not in tests") stay C#: more keys would move a few more rules but make the file harder to read.

## Consequences

- ✅ A Tier 1 rule is one JSON entry plus its descriptor, texts, docs and tests. No class.
- ✅ Tier 2 rules share checks (`When`, `Property`, `SameInstance`, `HttpApi`), so a fix to a check reaches every rule that uses it.
- ✅ One file to turn rules on and off, everywhere.
- ✅ `rules.json` shows every rule's tier and where its code is; tests keep it in step with the code.
- ⚠️ Table rules break the "one file pair per rule" convention; the catalog and `rules.json` say where each rule lives.
- ⚠️ Visual Studio and the build cannot report typos in `puthukkon.json`; the CLI does.
- ⚠️ Metadata is in two places for each rule (`rules.json`, `Descriptors.cs`); `RuleConsistencyTests` keeps them equal.
