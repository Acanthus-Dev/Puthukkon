# 11 — Rule table: `rules.json`, tiers, and turning rules on and off

Two JSON files, for two audiences:

| File | Who edits it | What it is for |
|---|---|---|
| `puthukkon.json` (in your repository) | **Users** | Turn rules on and off. Works in the CLI, Visual Studio and `dotnet build`. |
| [`src/Puthukkon.Core/rules.json`](../src/Puthukkon.Core/rules.json) | **Maintainers** | The list of every rule: category, severity, tier, where its code lives. Simple rules are defined here completely, with no C# class. |

Decision record: [ADR-0007](adr/0007-rule-table.md).

---

## For users: turning rules on and off

Put a `puthukkon.json` next to your solution (or in any folder above your projects):

```jsonc
{
  "$schema": "https://raw.githubusercontent.com/SamuraiKenshin/Puthukkon/main/docs/schemas/puthukkon.schema.json",
  "excludeRules": ["PTK030", "config"]   // turn off one rule and a whole category
}
```

or, to run only some rules:

```jsonc
{
  "rules": ["http", "async", "PTK061"]   // only these
}
```

- Entries are **rule IDs** (`PTK030`) or **category names** (`http`, `async`, `config`, … — any case). `puthukkon rules` lists both.
- `rules` empty or missing = all rules. `excludeRules` always wins.
- The same file works **everywhere**:
  - **CLI** (`puthukkon scan`, `fix`, …): command-line flags such as `--rules` win over the file.
  - **Visual Studio and `dotnet build`**: the NuGet package finds the nearest `puthukkon.json` above the project and hands it to the analyzers. (The CLI stops looking at the repository root; keep the file inside the repository so both see it.)
- Typos: the CLI stops with a clear message for an unknown rule or category. Visual Studio and the build cannot report it, so they ignore unknown names. Run `puthukkon scan` once after editing the file.
- Other keys in the file (`mode`, `severity`, `exclude`, `baseline`, `failOn`, `options`) are read by the CLI only. In Visual Studio and the build, set the mode with the `PuthukkonMode` MSBuild property or `.editorconfig` (see [04-cli-spec.md](04-cli-spec.md#configuration-precedence)).
- `.editorconfig` keeps working as before, e.g. `dotnet_diagnostic.PTK030.severity = none` or `= warning`. Use it to change a rule's **severity**. Use `puthukkon.json` to switch rules **on or off** in one place.
- A different file: set the MSBuild property `PuthukkonConfigFile` to its path (the file must still be named `puthukkon.json`), or to `none` to ignore it in the IDE and build.

---

## For maintainers: `rules.json`

Every rule has one entry. Example of each kind:

```jsonc
// Tier 1: defined completely here. No C# class.
{
  "id": "PTK081",
  "category": "Concurrency",
  "title": "BackgroundWorker → async/await and IProgress",
  "severity": "suggestion",
  "fix": "hint",
  "requires": ".NET Framework 4.5+ or .NET",
  "tier": "usage",
  "implementation": "json",
  "usages": [
    { "kind": "new", "type": "System.ComponentModel.BackgroundWorker" }
  ]
}

// Tier 2: declared in CheckRules.cs from shared checks.
{ "id": "PTK009", ..., "tier": "checks", "implementation": "checks" }

// Everything else: its own class, PTK010_SyncOverAsyncAnalyzer.
{ "id": "PTK010", ..., "tier": "complex", "implementation": "class" }
```

| Key | Required | Values |
|---|---|---|
| `id` | yes | `PTKnnn`. Permanent, never reused (golden rule 6). |
| `category` | yes | `Http`, `Async`, `Guards`, … (see `Categories.cs`). Users write it in `puthukkon.json` and `--rules`. |
| `title` | yes | Same text as `PTKnnn_Title` in `Resources.resx`. |
| `severity` | yes | `info`, `suggestion`, `warning` |
| `fix` | yes | `hint` (no fix), `automatic`, `behaviour-note` |
| `requires` | no | Framework or package the rule needs, shown by `puthukkon rules` |
| `tier` | yes | `usage`, `usage-filter`, `checks`, `complex`: see *Tiers* |
| `implementation` | yes | `json`, `checks`, `class`: where the code is |
| `enabledByDefault` | no | `false` for rules users turn on themselves (default `true`) |
| `usages` | only for `json` | The APIs to report: `kind` (`new`, `call`, `member`, `derive`, `attribute`), `type` (metadata name, e.g. ``System.ServiceModel.ClientBase`1``) and, for `call`/`member`, optional `members` (`this[]` = indexer) |

The file is embedded in `Puthukkon.Core.dll` and read once by `RuleCatalog`. It is checked strictly: an unknown key, a misspelt value or a `json` rule without `usages` stops every test with a message that names the rule and the key. The schema [`docs/schemas/rules.schema.json`](schemas/rules.schema.json) gives completion and checks in VS / VS Code.

---

## Tiers

The tier says **how much logic a rule needs**. It decides where the code goes.

| Tier | `tier` | The rule says… | How to recognise it | Code goes in | Today |
|---|---|---|---|---|---|
| 1 | `usage` | "API X is used" | Only types and member names | `rules.json` (`"implementation": "json"`) | 21 |
| 1b | `usage-filter` | "API X is used, unless…" | Like Tier 1, plus a small filter: replacement exists, not in a constructor, not where the SDK already warns, add a package, … | a `UsageAnalyzer` / `AsyncCounterpartAnalyzer` class | 35 |
| 2 | `checks` | "This code shape, with these conditions" | **One** starting point, no state between callbacks, a chain of `if (…) return;` | `CheckRules.cs` (`"implementation": "checks"`) when shared checks carry it, otherwise its class | 46 |
| 3 | `complex` | Anything more | Keeps state (start/end actions, collections), several starting points, data flow, or long and unlike any other rule | its own class | 45 |

Deciding for a new rule:

```
Is it only "API X is used" (+ maybe "type Y exists")?
 ├─ yes, nothing else ............................... Tier 1  → rules.json
 ├─ yes, plus a simple filter ....................... Tier 1b → UsageAnalyzer class
 └─ no
     One starting point, no state between callbacks?
      ├─ yes, conditions are (or can become) shared checks ...... Tier 2 → CheckRules.cs
      └─ no ..................................................... Tier 3 → own class
```

Extra test before moving a Tier 2 rule into `CheckRules.cs`: *do shared checks carry most of its logic?* If the rule is mostly logic no other rule needs (PTK007 splitting a query string, PTK008 splitting an `Authorization` value), keep its class: moving it would only relocate the code, and grow the builder for one rule. Its tier stays `checks`; its `implementation` stays `class`.

The tiers of existing rules were first set by a script from the shape of each class (base class, registered actions, state, length). Treat Tier 2 and Tier 3 as a first guess: when you touch a rule, check its tier and correct it.

`implementation` says where the code is **today**. Only Tier 1 and the first Tier 2 rules have moved so far (*Current state*); the other rules keep their class until someone moves them.

---

## Adding a rule

The usual steps from the [authoring guide](03-rule-authoring-guide.md) stay: catalog row and spec, descriptor in `Descriptors.cs`, texts in `Resources.resx`, `AnalyzerReleases.Unshipped.md`, `docs/rules/PTKnnn.md`, tests, CHANGELOG. What changes is where the metadata and the code go:

1. **Add the entry to `rules.json`** (in ID order). This replaces the old line in `RuleCatalog.cs`.
2. **Write the code for its tier:**

   **Tier 1**: set `"implementation": "json"` and list the `usages`. Done: `TableRulesAnalyzer` runs it. The message gets argument `{0}` = the API (e.g. `BackgroundWorker`, `Assembly.LoadFrom`) and `{1}` = an empty suffix.

   **Tier 2**: set `"implementation": "checks"` and add a declaration to [`CheckRules.cs`](../src/Puthukkon.Analyzers/Table/CheckRules.cs):

   ```csharp
   Rule.On<IPropertyReferenceOperation>(Descriptors.PTK009, OperationKind.PropertyReference)
       .Requires(HttpApi.HttpClient)                       // golden rule 3: silent without the type
       .Where(Property.Named("DefaultRequestHeaders"))     // cheap checks first
       .Where(When.Mutated(HttpApi.HeaderMutators))
       .Where(When.InOrdinaryMethod)
       .Where(SameInstance.AlsoCalls(HttpApi.Sends))       // walks the method body: last
   ```

   Reuse checks from [`Table/Checks.cs`](../src/Puthukkon.Analyzers/Table/Checks.cs) and area helpers such as [`Http/HttpApi.cs`](../src/Puthukkon.Analyzers/Http/HttpApi.cs). A new check goes there too, with its own small test in [`SharedCheckTests.cs`](../tests/Puthukkon.Analyzers.Tests/Core/SharedCheckTests.cs) (build a test rule from the check and run it with `new TableRulesAnalyzer(rule)`), so the next rule can use it.

   | Builder | Use |
   |---|---|
   | `Rule.On<T>(descriptor, kinds)` | Starts from an operation type and its `OperationKind`s. Reports the operation's code by default |
   | `Rule.OnSymbol<T>(descriptor, kind)` | Starts from declared symbols (methods, types, properties). Reports the symbol's name at its declaration by default |
   | `.Requires("Type")` | Silent in projects without the type (golden rule 3). Checks see it as `context.RequiredType` |
   | `.OnlyIf(capabilities => …)` | Silent unless the project passes the test, e.g. has the replacement API |
   | `.RequiresEntityFramework()` | Silent without EF6 / EF Core; needed by the `Ef` checks. The EF lookup is shared by all rules of a compilation |
   | `.Where(check)` | A condition; checks run in order, cheap ones first. A small lambda is fine for a condition only this rule has |
   | `.Report(op => [...])` / `.Report((op, context) => [...])` | Message arguments; the default is the code that was found. The second form sees the options and capabilities |
   | `.At(Locations.X)` | Where to report; the default is the whole operation |

   | Shared check | Passes when |
   |---|---|
   | `When.InOrdinaryMethod` | in an ordinary method (not a constructor, property, …) |
   | `When.CreatedPerCall` | the created object lives only as long as the method (not stored, returned, or created in a static constructor or `Main`) |
   | `When.NotInside(check)` | no enclosing operation passes `check`, up to the nearest lambda: reports a chain once |
   | `When.NoParameterOfType("Type")` | the containing method has no parameter of that type |
   | `When.NotInEntryPoint` / `When.NotInTopLevelStatements` | not in `Main` (or its local functions) / not in top-level statements |
   | `When.NotInLambda` | not inside a lambda |
   | `When.NotInTypeEndingWith("Tests", …)` | in a type whose name has none of the endings |
   | `When.InLoopUnconditionally` | in a loop, on every pass (no `if`, `?:` or `try` in between) |
   | `When.Mutated("Add", …)` | the value is assigned, or one of the methods is called on it |
   | `Call.Named("M", …)` | a call to one of the methods, on any type: pair it with a check on the instance |
   | `Call.To("M", …)` / `Call.ToOrDerived("M", …)` | a call to one of the methods on the required type (or a type derived from it) |
   | `Call.ToAnyOf(["T1", "T2"], "M", …)` | a call to one of the methods on one of the types |
   | `Call.WrittenOnAnInstance` | written as `x.M(...)` |
   | `Creation.OfRequiredType` / `Creation.ConstructorNotObsolete` | `new` of the required type / with a constructor the SDK does not mark obsolete |
   | `Property.Named("P")` / `Property.NamedOnDerived("P")` / `Property.IsStatic` | a property with that name on the required type (or a derived type) / a static property |
   | `Method.Ordinary` / `Method.PublicApi` / `Method.Returns("T", …)` / `Method.TakesRequiredType` | symbol rules: an ordinary method / public method of a public type, not an override / returns one of the types, also as `Task<T>` / has a parameter of the required type |
   | `Class.HasFieldOfRequiredType` / `Class.HasFieldOfAnyType("T", …)` | symbol rules: a field of the required type / of one of the types |
   | `Ef.CalledOnContext` / `Ef.CreatesContext` | a call on a `DbContext` / `new` of a `DbContext` |
   | `SameInstance.AlsoCalls(m => …)` | used on a field or property that the same method also calls a matching method on |
   | `Locations.CreationSpan` / `Locations.MethodName` | report on `new T(...)` without the initializer / on the method name |

   Rules with a code fix, several findings per operation, or a syntax node as starting point are not supported by the builder; they keep their class.

   **Tier 1b and 3**: a class, as described in the authoring guide; `"implementation": "class"`.

3. **Tests**: a rule run by the table gets a test class named after it that derives from `TableRuleTests`:

   ```csharp
   public class PTK081Tests : TableRuleTests      // the rule ID comes from the class name
   {
       protected override string Positive => """ ... {|PTK081:new BackgroundWorker()|} ... """;
   }
   ```

   Like every rule it gets the free tests (positive sample, generated code, severity `none`, excluded in `puthukkon.json`). The other table rules are switched off in its tests. The full test matrix of [05-testing-strategy.md](05-testing-strategy.md) still applies.

`RuleConsistencyTests` fail when the pieces disagree: an entry says `json` but a class exists, `checks` without a declaration in `CheckRules.cs`, a table rule whose tests do not use `TableRuleTests`, or `enabledByDefault` different from the descriptor.

## Moving an existing rule into the table

1. Check the rule really is Tier 1 or Tier 2 (above).
2. Tier 1: copy the `Usage.*(...)` arguments of the class into `usages`. Tier 2: write the declaration in `CheckRules.cs`, moving private helpers into shared checks.
3. Set `implementation`, delete the analyzer class.
4. In the test file change only the base class to `TableRuleTests` (and drop the now unused `using`). **Leave the test cases alone**: they prove the behaviour did not change.
5. Build, test, update the CHANGELOG.

---

## How it works inside

- **`RuleCatalog`** ([`RuleCatalog.cs`](../src/Puthukkon.Core/RuleCatalog.cs)) reads the embedded `rules.json` with a small built-in JSON reader (analyzers cannot depend on System.Text.Json inside Visual Studio). The CLI, scoring and reports use it as before.
- **`TableRulesAnalyzer`** ([`Table/TableRulesAnalyzer.cs`](../src/Puthukkon.Analyzers/Table/TableRulesAnalyzer.cs)) is one Roslyn analyzer that reports all table rules. Roslyn allows one analyzer to report many rule IDs. At compilation start it registers only the rules that are on, so rules turned off cost nothing.
- **`RuleSwitches`** ([`RuleSwitches.cs`](../src/Puthukkon.Core/RuleSwitches.cs)) reads `rules` / `excludeRules` from `puthukkon.json`. Every analyzer, class or table, asks it before registering anything. The file arrives as an `AdditionalFiles` item, added by [`build/Puthukkon.Analyzers.targets`](../src/Puthukkon.Package/build/Puthukkon.Analyzers.targets). That is the only file access analyzers are allowed (golden rule 2).
- The **CLI** ignores that `AdditionalFiles` copy: it has already merged `puthukkon.json` with the command line, and `--rules` must win.

Why some things are **not** in `rules.json`:

- **Descriptors** stay in `Descriptors.cs` with literal IDs, categories and severities, because the Roslyn release-tracking analyzers (RS2000–RS2008) read them there to check `AnalyzerReleases.*.md`. A test keeps them equal to `rules.json`.
- **User-defined rules** are not supported. Roslyn needs every rule ID when the analyzer loads, rules need tests and permanent IDs, and "report use of API X" for your own APIs is what Microsoft's [BannedApiAnalyzers](https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.BannedApiAnalyzers/BannedApiAnalyzers.Help.md) already does (golden rule 7).
- **Logic as text** (expressions in JSON, loaded at runtime) is not supported. It would not compile-check, could run any code inside the IDE, and most rule logic cannot be written as an expression tree anyway. Logic stays in C#: shared checks for Tier 2, classes for Tier 3.

## Current state

| | Count |
|---|---|
| Rules in `rules.json` | 147 |
| `"implementation": "json"` (Tier 1, no class) | 21: PTK034, PTK065, PTK072, PTK073, PTK081, PTK100, PTK101, PTK105, PTK106, PTK110, PTK111, PTK130, PTK132, PTK150, PTK151, PTK171, PTK213, PTK214, PTK221, PTK222, PTK244 |
| `"implementation": "checks"` (Tier 2) | 12: PTK003, PTK009, PTK015, PTK035, PTK064, PTK070, PTK112, PTK142, PTK143, PTK155, PTK158, PTK241 |
| `"implementation": "class"` | 114 |

Every Tier 2 rule has been reviewed. These 34 keep their class, for the reason given:

| Reason | Rules |
|---|---|
| Has a code fix (the builder carries no fixes) | PTK008, PTK043, PTK052, PTK062, PTK098, PTK156, PTK175, PTK177, PTK191, PTK223, PTK242, PTK282 |
| Logic of its own, no shared check would carry it | PTK007, PTK016, PTK019, PTK033, PTK051, PTK060, PTK066, PTK091, PTK094, PTK096, PTK099, PTK102, PTK108, PTK134, PTK154, PTK157, PTK176 |
| One action over several operation kinds, with logic of its own | PTK116, PTK240, PTK243 |
| Starts from syntax; `Rule.OnSyntax` would serve only this rule | PTK220 |
| Borderline: mostly MVVM-specific checks | PTK042 |

Re-tiered during the review: PTK004 to Tier 1b (WebClient is used, unless the SDK already marks it obsolete) and PTK086 to Tier 3 (two separate actions: `lock` statements and `Monitor.Enter`).

Next steps are in the [backlog](08-backlog.md) (T-901 onwards).
