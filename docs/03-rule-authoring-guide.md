# 03 — Rule Authoring Guide

Step-by-step recipe for adding a rule. Follow it exactly; it is what Claude Code uses for every rule task.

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

Add the rule to `RuleMetadata` (ID, category, weight, behaviour-note flag, required capabilities) and to `AnalyzerReleases.Unshipped.md`.

## 3. Analyzer skeleton

```csharp
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK001_ManualJsonDeserializationAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Descriptors.PTK001];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterCompilationStartAction(start =>
        {
            var caps = CompilationCapabilities.Create(start.Compilation);
            var symbols = Ptk001Symbols.TryCreate(start.Compilation);   // cache well-known symbols once
            if (symbols is null) return;                                // types not present → rule silent

            start.RegisterOperationBlockAction(block => Analyze(block, symbols, caps));
        });
    }
}
```

Rules:
- Cache symbols at compilation start; compare with `SymbolEqualityComparer.Default`.
- Match on **symbols**, not names (`JsonConvert.DeserializeObject` must resolve to `Newtonsoft.Json.JsonConvert`).
- Put everything the fix needs into `Diagnostic.Properties` (variant name, variable names to remove).
- Report on the narrowest meaningful location; put extra statements in `additionalLocations`.
- Read options via `PuthukkonOptions.For(context.Options, tree)`.

## 4. Code fix skeleton

```csharp
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK001_ManualJsonDeserializationCodeFix)), Shared]
public sealed class PTK001_ManualJsonDeserializationCodeFix : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ["PTK001"];
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];
        var variant = diagnostic.Properties["Variant"];
        context.RegisterCodeFix(
            CodeAction.Create(
                title: Resources.PTK001_FixTitle,
                createChangedDocument: ct => ApplyAsync(context.Document, diagnostic, ct),
                equivalenceKey: $"PTK001.{variant}"),
            diagnostic);
    }
}
```

Rules:
- Preserve leading/trailing trivia of replaced statements (comments must survive).
- Add usings with `ImportAdder.AddImportsAsync` after annotating new nodes with `Simplifier.AddImportsAnnotation`.
- Remove usings that became unused only if the fix introduced the removal (e.g. `Newtonsoft.Json` no longer referenced in the file).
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

Use markup syntax: `{|PTK001:...|}` for expected spans, `[|...|]` when only one rule in the test.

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
