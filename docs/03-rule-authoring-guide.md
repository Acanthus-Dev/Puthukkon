# 03 — Rule Authoring Guide

Step-by-step recipe for adding a rule. Follow it exactly; it is what Claude Code uses for every rule task.

## 0. Pick the tier

Decide first how much logic the rule needs: it decides where the code goes. Tier 1 ("API X is used") needs no class at all, Tier 2 is a short declaration from shared checks. See [11-rule-table.md](11-rule-table.md#tiers).

## 1. Claim an ID and spec it

1. Pick the next free ID in the category range (catalog numbering: HTTP 001–009, Async 010–019, Guards 020–029, Config 030–039, MVVM 040–049, JSON 050–059, Data 060–069, Logging 070–079, Concurrency 080–089, Language 090–099; 100+ for later categories).
2. Add/confirm the row and detailed spec in `docs/02-rules-catalog.md`: detection shape, fix variants, capability requirements, "if unavailable" behaviour, behaviour notes, not-flagged cases.
3. Check built-in overlap (`IDE*`, `CA*`, `SYSLIB*`). Record the result in the spec.

## 2. Descriptor

`src/Puthukkon.Analyzers/Descriptors.cs`

```csharp
public static readonly DiagnosticDescriptor PTK001 = new(
    id: "PTK001",
    title: new LocalizableResourceString(nameof(Resources.PTK001_Title), Resources.ResourceManager, typeof(Resources)),
    messageFormat: new LocalizableResourceString(nameof(Resources.PTK001_Message), Resources.ResourceManager, typeof(Resources)),
    category: Categories.Http,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: new LocalizableResourceString(nameof(Resources.PTK001_Description), Resources.ResourceManager, typeof(Resources)),
    helpLinkUri: HelpLinks.For("PTK001"),
    customTags: ["Puthukkon", "Modernization"]);
```

Add the rule to [`src/Puthukkon.Core/rules.json`](../src/Puthukkon.Core/rules.json) (ID, category, title, severity, fix, requirement, tier, implementation; see [11-rule-table.md](11-rule-table.md)) and to `AnalyzerReleases.Unshipped.md`. Category, severity and on/off-by-default must match the descriptor; `RuleConsistencyTests` checks it.

Tier 1 and Tier 2 rules stop here with the code: write their `usages` in `rules.json` or their declaration in `Table/CheckRules.cs` ([11-rule-table.md](11-rule-table.md#adding-a-rule)) and continue with step 5 (tests). Steps 3–4 are for rules with their own class.

## 3. Analyzer skeleton

```csharp
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK012_ThreadSleepAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK012)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Threading.Thread") is not { } thread)   // type not present → rule silent
            return;

        context.RegisterOperationAction(c => { /* ... */ c.ReportDiagnostic(Finding(location, fix: "Delay", args: [name])); },
            OperationKind.Invocation);
    }
}
```

The base class sets concurrency, skips generated code and resolves capabilities once per compilation.

Rules:
- Cache symbols at compilation start; compare with `SymbolEqualityComparer.Default` (`symbol.Is(other)`).
- Match on **symbols**, not names (`JsonConvert.DeserializeObject` must resolve to `Newtonsoft.Json.JsonConvert`).
- An operation kind can have several types (`OperationKind.Loop` covers `for`, `foreach` and `while`): test, do not cast.
- `Finding(..., fix: null)` means "no fix for this occurrence"; say why in the message with `Suffix.NoFix(...)`. The IDE, fix-all and the CLI all read this.
- Put everything the fix needs into `Diagnostic.Properties`.
- Put patterns that analyzer and fix both match into Core.
- Report on the narrowest meaningful location.
- Read options via `PuthukkonOptions.For(context.Options, tree)`.

Rules that only recognise the use of a type or member do not need their own class: list them in `rules.json` (Tier 1). Neither do those whose only filters are `skipObsolete`, `onlyIfTypeExists` or `addPackage` (Tier 1b, see [11-rule-table.md](11-rule-table.md)). Those that need a filter written in code use `UsageAnalyzer`; see *Usage rules* below.

### Usage rules

Many hints only depend on the use of a type or member. Without any filter they are Tier 1 and need no class: list the APIs under `usages` in `rules.json`. When the only filters are "skip what the SDK marks obsolete", "only if type T exists" or "add package X", they are still just a `rules.json` entry, with `skipObsolete`, `onlyIfTypeExists` or `addPackage`. With a filter written in code they derive from `UsageAnalyzer`, name the APIs and override what narrows the match:

```csharp
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK085_WaitHandleAnalyzer() : UsageAnalyzer(
    Descriptors.PTK085, Usage.Call("System.Threading.WaitHandle", "WaitOne", "WaitAny", "WaitAll"))
{
    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) =>
        AsyncContext.IsInAsyncFunction(operation.Syntax);
}
```

| Member | Use |
|---|---|
| `Usage.New` / `Call` / `Member` / `Derive` / `Attribute` | What counts as a use: constructor, method, property or field, base type, attribute |
| `AppliesTo` | Whether the rule makes sense in this project, e.g. because the replacement exists |
| `Accepts` | Looks at one match, e.g. only in loops or async functions |

Message argument 0 is the API, argument 1 an empty suffix.

Calls with an async counterpart derive from `AsyncCounterpartAnalyzer`; the fix is `AwaitCounterpartCodeFix`.

## 4. Code fix skeleton

```csharp
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK013_StartNewCodeFix)), Shared]
public sealed class PTK013_StartNewCodeFix() : PuthukkonCodeFixProvider("PTK013", FixResources.PTK013_Fix)
{
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        context.Editor.ReplaceNode(node, /* new node */);
        context.AddUsing("System.Threading.Tasks");
    }
}
```

`Apply` is called once per finding, always with nodes of the original tree (ADR-0005).

Rules:
- Preserve leading/trailing trivia of replaced statements (comments must survive).
- Use `context.TypeName` / `context.ImportedMember` for type references: they add the using and shorten the name.
- Call `context.TrimUsing` for namespaces the fix may have made unnecessary; it only removes them if they are unused.
- When several findings can share a node, guard with `context.Once(node)`.
- A call or `new` can stand alone as a statement, most other expressions cannot. Skip those with `operation.IsDiscarded()` if the fix returns another kind of expression.
- Making something lazy or eager changes when it runs. Check what happens in between.
- Never produce code that fails to compile — the test harness verifies this.

## 5. Tests (mandatory matrix)

File: `tests/Puthukkon.Analyzers.Tests/Http/PTK001Tests.cs`

| # | Test | Reference assemblies |
|---|---|---|
| 1 | Positive: each detection shape reports exactly the expected span | net10 |
| 2 | Negative: look-alike code not flagged (same method names on other types, json reused) | net10 |
| 3 | Fix: each variant produces expected code, compiles | net10 |
| 4 | Fix preserves comments and formatting | net10 |
| 5 | Fix-all in document / project produces consistent result | net10 |
| 6 | Capability missing → silent or info variant | net472 (no package) |
| 7 | Capability via package on net472 → full fix | net472 + package |
| 8 | Options: severity/mode/config keys honoured | net10 |
| 9 | Generated code (`.g.cs`, `[GeneratedCode]`) not flagged | net10 |

Libraries that are too large or too old for the tests are declared in `Stubs.cs`. `RobustnessTests` runs all rules on unusual, broken and unfinished code; a new rule is included automatically.

Use markup syntax: `{|PTK001:...|}` for expected spans, `[|...|]` when only one rule in the test.

Test classes of rules with their own class derive from `RuleTests<TAnalyzer, TFix>` or `HintTests<TAnalyzer>`. Rules run by the table derive from `TableRuleTests` and are named `PTKnnnTests`: the rule ID comes from the class name, and the other table rules are switched off in the test. Every rule gets the free tests: positive sample, generated code, severity `none`, excluded in `puthukkon.json`.

## 6. Rule page

Create `docs/rules/PTK001.md`:

```markdown
# PTK001 — Manual JSON read/deserialize → GetFromJsonAsync

| | |
|---|---|
| Category | HTTP |
| Default severity | Warning |
| Code fix | Yes |
| Requires | System.Net.Http.Json (built in on .NET 5+, NuGet on .NET Framework) |

## Why
## What is flagged
## How to fix (before / after)
## When the fix is not offered
## Configuration
## Suppress
```

## 7. Done checklist

Same as "Definition of done" in `CLAUDE.md`.
