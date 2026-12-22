# ADR-0005: One fix pipeline per document instead of BatchFixer

- Status: Accepted
- Date: 2026-12-22

## Context

The plan was `WellKnownFixAllProviders.BatchFixer` for most rules and a custom provider where merging conflicts. `BatchFixer` applies every fix separately and merges the text changes. Many Puthukkon fixes touch shared places: the `using` list, the `partial` modifier of a class, a constructor that assigns several commands. Those merges conflict, and dropped changes are silent.

The CLI also needs to apply many fixes to a file without going through light-bulb code actions.

## Decision

- Every fix derives from `PuthukkonCodeFixProvider` and only describes the edit for one finding (`Apply`).
- `FixDocumentAsync(document, diagnostics)` runs all edits for one rule and one file on a single `SyntaxEditor`, then handles usings, simplification and formatting once.
- The light bulb, fix-all (`FixAllProvider.Create`) and the CLI all call that method.

## Consequences

- ✅ IDE, fix-all and CLI give the same result.
- ✅ Fixing one finding never invalidates another one in the same file.
- ⚠️ A fix can only change the document that holds the finding.
- ⚠️ Fixes work on the original tree, so edits of overlapping nodes need `ReplaceNode` with a callback.
