# 10 — How Puthukkon Works, End to End

This guide follows one piece of legacy code from the moment a developer types it to the moment it is fixed, reported
and gated in CI. It names the classes that do each step, so you can open them side by side with this page. Read
[01-architecture.md](01-architecture.md) first if you want the overview without the code, and
[09-local-setup.md](09-local-setup.md) to build and run everything mentioned here.

The running example is **PTK001**: reading an HTTP response into a string and then deserializing it, which becomes
`GetFromJsonAsync` / `ReadFromJsonAsync`.

---

## 1. The big picture

Puthukkon is one rules engine with two front ends. The rules are ordinary Roslyn analyzers and code fixes. The NuGet
package hands them to the compiler and the IDE; the CLI hosts them itself.

```mermaid
flowchart LR
    subgraph Engine["Rules engine (netstandard2.0)"]
        Core["Puthukkon.Core<br/>capabilities, options,<br/>pattern matchers, rule catalog"]
        Analyzers["Puthukkon.Analyzers<br/>one DiagnosticAnalyzer per rule"]
        Fixes["Puthukkon.CodeFixes<br/>one CodeFixProvider per fixable rule"]
        Core --> Analyzers
        Core --> Fixes
    end

    subgraph NuGet["Front end 1: NuGet package"]
        Package["Acanthus.Puthukkon.Analyzers.nupkg<br/>analyzers/dotnet/cs/*.dll<br/>build/*.targets + globalconfig"]
        IDE["Visual Studio / Rider / VS Code<br/>squiggles + light bulb"]
        Build["dotnet build / MSBuild<br/>warnings in the build log"]
        Package --> IDE
        Package --> Build
    end

    subgraph Tool["Front end 2: dotnet tool"]
        Cli["Puthukkon.Cli (net10.0)<br/>scan · fix · score · baseline · report"]
        Reports["Console · JSON · SARIF · HTML"]
        Cli --> Reports
    end

    Analyzers --> Package
    Fixes --> Package
    Analyzers --> Cli
    Fixes --> Cli
```

Because both front ends load the **same three assemblies**, the IDE, the build and the CLI always agree about what is
a finding and what the fix produces. The only difference is the version: the IDE and build use the package version the
project references; the CLI uses the copy it was built with
([RuleEngine.cs](../src/Puthukkon.Cli/Analysis/RuleEngine.cs) ignores the project's package reference on purpose).

| Project | Target | Role in the flow |
|---|---|---|
| [Puthukkon.Core](../src/Puthukkon.Core/) | netstandard2.0 | Answers "what can this project use?", reads options, matches multi-statement patterns, lists all rules |
| [Puthukkon.Analyzers](../src/Puthukkon.Analyzers/) | netstandard2.0 | Finds legacy code and decides, per occurrence, whether a fix is safe |
| [Puthukkon.CodeFixes](../src/Puthukkon.CodeFixes/) | netstandard2.0 | Rewrites the code for findings the analyzer marked as fixable |
| [Puthukkon.Package](../src/Puthukkon.Package/) | – | Packs the three DLLs plus MSBuild glue into `Acanthus.Puthukkon.Analyzers.nupkg` |
| [Puthukkon.Cli](../src/Puthukkon.Cli/) | net10.0 | Loads whole solutions, runs rules, applies fixes, verifies the build, writes reports |

Everything that runs inside the compiler targets `netstandard2.0` and references a pinned, old Roslyn version
(ADR-0002), so the same DLL loads in a .NET Framework 4.7.2 project in VS 2022 and in a .NET 10 project on Linux.

---

## 2. The running example

A .NET Framework 4.7.2 Web API project (this is
[tests/samples/Legacy472/Legacy472.WebApi/PortClient.cs](../tests/samples/Legacy472/Legacy472.WebApi/PortClient.cs)):

```csharp
public async Task<Port> GetAsync(int id)
{
    var response = await _client.GetAsync("ports/" + id);
    response.EnsureSuccessStatusCode();
    var json = await response.Content.ReadAsStringAsync();
    var port = JsonConvert.DeserializeObject<Port>(json);
    return port;
}
```

What we want, when it is safe:

```csharp
public async Task<Port> GetAsync(int id)
{
    var port = await _client.GetFromJsonAsync<Port>("ports/" + id);
    return port;
}
```

The rest of this page shows every step between the two.

---

## 3. Stage 1 — The rule is defined

Every rule exists in four places, all keyed by its permanent ID:

| What | Where | Used by |
|---|---|---|
| `DiagnosticDescriptor` (ID, category, default severity, help link) | [Descriptors.cs](../src/Puthukkon.Analyzers/Descriptors.cs) | Roslyn: IDE, build, `.editorconfig` severities |
| Title, message, description | [Resources.resx](../src/Puthukkon.Analyzers/Resources.resx) | The descriptor. PTK001's message is `Use '{0}' instead of reading a string and deserializing it{1}` |
| `RuleMetadata` (category, severity, fix kind, requirement, tier, where the code is) | [rules.json](../src/Puthukkon.Core/rules.json), read by [RuleCatalog.cs](../src/Puthukkon.Core/RuleCatalog.cs) | CLI: `--rules http`, `puthukkon rules`, scoring, severity mapping in reports; the table analyzer ([11-rule-table.md](11-rule-table.md)) |
| Release tracking | [AnalyzerReleases.Unshipped.md](../src/Puthukkon.Analyzers/AnalyzerReleases.Unshipped.md) | RS2008 analyzer release check at build time |

The help link points at the rule's page on the website, which is built from [docs/rules/PTK001.md](rules/PTK001.md). The
IDE opens it when a developer clicks the rule ID.

---

## 4. Stage 2 — The compiler loads the analyzer

When the project references the NuGet package, NuGet puts the three DLLs from `analyzers/dotnet/cs/` on the
compiler's analyzer list and imports
[build/Acanthus.Puthukkon.Analyzers.targets](../src/Puthukkon.Package/build/Acanthus.Puthukkon.Analyzers.targets). That targets file reads
the MSBuild property `PuthukkonMode` (default `standard`) and adds the matching
`puthukkon.<mode>.globalconfig`, which contains a single key, `puthukkon.mode = <mode>`, at `global_level = -1` so that
any `.editorconfig` value wins.

```mermaid
sequenceDiagram
    participant MSB as MSBuild / IDE
    participant CSC as C# compiler (Roslyn)
    participant Base as PuthukkonAnalyzer (base class)
    participant Caps as CompilationCapabilities
    participant Rule as PTK001 analyzer

    MSB->>CSC: sources, references, analyzers, .editorconfig + globalconfig
    CSC->>Base: Initialize(context)
    Base->>CSC: EnableConcurrentExecution, skip generated code,<br/>RegisterCompilationStartAction
    CSC->>Base: compilation start
    Base->>Caps: Create(compilation) (cached per compilation)
    Base->>Rule: Start(context, capabilities)
    Rule->>Caps: HasType("System.Net.Http.HttpContent")?
    alt no HttpClient at all
        Rule-->>CSC: register nothing → rule is silent for this project
    else HttpClient exists
        Rule->>Caps: HasType("System.Net.Http.Json.HttpClientJsonExtensions")?
        Rule->>CSC: RegisterSyntaxNodeAction(InvocationExpression)
    end
```

Two pieces matter here:

- **[PuthukkonAnalyzer.cs](../src/Puthukkon.Analyzers/PuthukkonAnalyzer.cs)** is the base class of every rule with
  its own class. It is where the golden rules are enforced once: concurrent execution, no analysis of generated code,
  capabilities resolved once per compilation, and silence when `puthukkon.json` turns the rule off. A rule only
  implements `Start`. Registering nothing keeps the rule silent. Simple rules have no class: the
  [TableRulesAnalyzer](../src/Puthukkon.Analyzers/Table/TableRulesAnalyzer.cs) runs them from `rules.json` and
  `CheckRules.cs` with the same guarantees ([11-rule-table.md](11-rule-table.md)).
- **[CompilationCapabilities.cs](../src/Puthukkon.Core/CompilationCapabilities.cs)** answers "does this project have
  type X / member Y / C# version Z?" by looking at the **actual compilation**, never at the target framework moniker
  (ADR-0003). That is why a net472 project that references the `System.Net.Http.Json` package gets the fix, and a
  net472 project without it gets a hint instead. Lookups are cached in a `ConcurrentDictionary` and the instance is
  cached per compilation in a `ConditionalWeakTable`.

---

## 5. Stage 3 — The analyzer finds the pattern

For every method call in the project, the PTK001 callback
([PTK001_ManualJsonDeserializationAnalyzer.cs](../src/Puthukkon.Analyzers/Http/PTK001_ManualJsonDeserializationAnalyzer.cs))
runs a chain of matchers from Core. Each one either returns a typed description of what it found or `null`, which ends
the check.

```mermaid
flowchart TD
    A["InvocationExpression<br/>JsonConvert.DeserializeObject&lt;Port&gt;(json)"] --> B{"JsonCall.TryMatch<br/>Newtonsoft or System.Text.Json<br/>deserialize call?"}
    B -- no --> X1[stop]
    B -- yes --> C{"HttpJsonRead.TryMatch<br/>is the input from<br/>await content.ReadAsStringAsync()<br/>in the statements just before,<br/>and used nowhere else?"}
    C -- no --> X2[stop]
    C -- yes --> D{"Is System.Net.Http.Json<br/>available? (capabilities)"}
    D -- no --> I["Report at Info:<br/>'... (add package System.Net.Http.Json to enable this)'<br/>no Fix property"]
    D -- yes --> E{"JsonFixability.Blocker<br/>settings? Newtonsoft-only model?<br/>Newtonsoft exception caught?"}
    E -- blocker found --> H["Report at Warning with reason suffix<br/>'(no automatic fix: ...)'<br/>no Fix property"]
    E -- safe --> F["Report at Warning<br/>Fix = 'Get' (whole chain)<br/>or 'Read' (keep response)"]
```

The matchers live in Core so the analyzer and the fix share them:

- [JsonCall.cs](../src/Puthukkon.Core/Json/JsonCall.cs) recognises serializer calls of both libraries and their
  arguments (type arguments, options, settings).
- [HttpJsonRead.cs](../src/Puthukkon.Core/Json/HttpJsonRead.cs) walks back through the preceding statements:
  `GetAsync` → optional `EnsureSuccessStatusCode()` → `ReadAsStringAsync` → deserialize. It records which statements
  become unnecessary (`Removed`), whether the whole chain can collapse into `GetFromJsonAsync` (`Get`), and any
  `ConfigureAwait` argument to carry over.
- [JsonFixability.cs](../src/Puthukkon.Analyzers/Json/JsonFixability.cs) and
  [JsonPortability.cs](../src/Puthukkon.Core/Json/JsonPortability.cs) decide whether switching from Newtonsoft to
  System.Text.Json is safe for this model type. "Needs review" types (for example, public fields or non-public setters)
  are fixable only when `puthukkon.mode = aggressive`, which the analyzer reads through
  [PuthukkonOptions.cs](../src/Puthukkon.Core/PuthukkonOptions.cs).

### The analyzer decides, the fix obeys

The most important design choice in the whole system: **the analyzer decides whether an occurrence is fixable, not
the code fix.** It records that decision in the diagnostic's `Properties`
([DiagnosticProperties.cs](../src/Puthukkon.Core/DiagnosticProperties.cs)):

| Property | Meaning |
|---|---|
| `Fix` | Present only when a fix is safe; its value names the variant (`Get` / `Read` for PTK001) |
| `Informational` | The occurrence is a "prerequisite missing" hint (add a package first) |
| `Key`, `Name`, `Extra` | Rule-specific data the fix or the CLI needs, so nothing is analyzed twice |
| `Sensitive` | The flagged text is a secret; it must not appear in reports or baseline fingerprints |

`PuthukkonAnalyzer.Finding(...)` builds the diagnostic with these properties. When no fix is offered, the message
gets a suffix that says why (`Suffix.AddPackage`, `Suffix.NoFix`, `Suffix.BehaviourNote`), so the developer is never
left guessing.

For our sample, `System.Net.Http.Json` 8.0.1 is referenced, so the finding is reported at **Warning**. If the `Port`
model passes the portability check, it carries `Fix = Get`, because the response is not used for anything except the
read.

---

## 6. Stage 4 — The developer sees the finding

The diagnostic now flows through plain Roslyn:

| Host | What the developer sees |
|---|---|
| Visual Studio / Rider / VS Code | A squiggle on `JsonConvert.DeserializeObject<Port>(json)`, the message, a link to the rule page, and a light bulb when `Fix` is present |
| `dotnet build` | `warning PTK001: Use 'GetFromJsonAsync' instead of reading a string and deserializing it` |
| CI build with `TreatWarningsAsErrors` | A build error, if the team chose that |

Severity is configured the standard way, in `.editorconfig`:

```ini
[*.cs]
dotnet_diagnostic.PTK001.severity = warning   # none | silent | suggestion | warning | error
puthukkon.mode = standard                     # conservative | standard | aggressive
```

`#pragma warning disable PTK001` and `[SuppressMessage]` work as with any other analyzer.

---

## 7. Stage 5 — The fix rewrites the code

When the developer clicks the light bulb (or runs "Fix all in document / project / solution", or the CLI runs `fix`),
Roslyn calls the code fix. All fixes inherit from
[PuthukkonCodeFixProvider.cs](../src/Puthukkon.CodeFixes/Infrastructure/PuthukkonCodeFixProvider.cs), and **every path
runs the same method, `FixDocumentAsync`** (ADR-0005). A single fix is simply `FixDocumentAsync` with one diagnostic;
fix-all is the same call with all of a document's diagnostics.

```mermaid
flowchart TD
    S["RegisterCodeFixesAsync<br/>offers an action only if<br/>diagnostic has the Fix property"] --> F
    FA["Fix all (IDE)<br/>FixAllProvider → per document"] --> F
    CLI["CLI Fixer"] --> F
    F["FixDocumentAsync(document, diagnostics)"] --> L["for each diagnostic, in source order:<br/>rule.Apply(FixContext, diagnostic, node)<br/>queues edits on one SyntaxEditor"]
    L --> T["FixSyntax.Tidy: clean up blank lines"]
    T --> U["Usings.Add: add queued usings<br/>(skips ones already covered, incl. global usings)"]
    U --> R["Simplifier.ReduceAsync:<br/>shorten global::Ns.Type names"]
    R --> TR["Usings.TrimAsync: remove usings the fix made unused<br/>(then simplify again)"]
    TR --> FM["Formatter.FormatAsync on annotated nodes only"]
    FM --> D["new Document"]
```

A rule's fix only implements `Apply`: "here is one finding, queue the edits." For PTK001
([PTK001_ManualJsonDeserializationCodeFix.cs](../src/Puthukkon.CodeFixes/Http/PTK001_ManualJsonDeserializationCodeFix.cs)):

1. Re-runs the same `JsonCall` / `HttpJsonRead` matchers on the original tree to get the pieces.
2. Builds `client.GetFromJsonAsync<Port>(url[, options][, ct])` (or `response.Content.ReadFromJsonAsync<Port>(...)`) with
   `SyntaxFactory`, carrying over `ConfigureAwait(...)` if the old call had one.
3. Replaces the deserialize call, removes the statements in `Removed`, and merges their leading comments onto the
   remaining statement so no comment is lost.
4. Asks [FixContext](../src/Puthukkon.CodeFixes/Infrastructure/FixContext.cs) to add `using System.Net.Http.Json;`
   and to trim `using Newtonsoft.Json;` / `using System.Text.Json;` if they are no longer used.

The base class then does the shared clean-up. Because every rule goes through one `SyntaxEditor` per document, many
findings in one file are applied in one pass without overlapping edits, and `FixContext.Once(node)` stops two findings
from editing a shared node (such as a class made `partial`) twice.

---

## 8. Stage 6 — The CLI: scanning a whole solution

The IDE works one file at a time. The CLI works on an estate: `puthukkon scan path/to/Solution.sln`.

```mermaid
flowchart TD
    P["Program.cs → CliApp<br/>System.CommandLine parses args"] --> T["ScanTarget.Resolve<br/>.sln / .slnx / .csproj / folder"]
    T --> C["Settings merge:<br/>CLI flags → puthukkon.json → .editorconfig → rule defaults"]
    C --> W["Workspaces.LoadAsync<br/>MSBuildWorkspace (MSBuild runs out of process)"]
    W --> V{"All projects loaded,<br/>compilable and restored?"}
    V -- no --> E3["exit 3: workspace load failure"]
    V -- yes --> S["Scanner.ScanAsync<br/>per project (each target framework)"]
    S --> RE["RuleEngine.AnalyzeAsync<br/>compilation.WithAnalyzers(selected rules,<br/>options overlaid on .editorconfig)"]
    RE --> M["Merge findings across target frameworks<br/>fixable only if every framework agrees"]
    M --> SC["Scoring.Calculate per project and category"]
    SC --> RB["ReportBuilder.Build<br/>severity filter, baseline, --compare"]
    RB --> OUT["Report writers: Console · JSON · SARIF · HTML"]
    RB --> G{"--fail-on gate"}
    G -- passed --> E0["exit 0"]
    G -- failed --> E1["exit 1"]
```

Step by step, with the class that does it:

1. **Resolve the target** — [Workspaces.cs](../src/Puthukkon.Cli/Analysis/Workspaces.cs) `ScanTarget.Resolve`. A folder
   with exactly one solution uses it; with none, all `*.csproj` below it (outside `bin`/`obj`).
2. **Merge settings** — [CommonOptions.cs](../src/Puthukkon.Cli/Commands/CommonOptions.cs) `Settings` and
   [ConfigFile.cs](../src/Puthukkon.Cli/Configuration/ConfigFile.cs). Rules can be IDs or categories
   ([RuleSelection.cs](../src/Puthukkon.Cli/Configuration/RuleSelection.cs)). Unknown keys in `puthukkon.json` are an
   error.
3. **Load** — `Workspaces.LoadAsync` opens the solution through `MSBuildWorkspace`. Roslyn runs MSBuild in its own
   build-host process, so no MSBuild locator is needed (ADR-0006). The load is **strict**: a missing project, missing
   references or unrestored packages stop the run with exit code 3. Without packages, types are unknown and rules stay
   silent, so a partial load would look like a clean project and wrongly pass the CI gate.
4. **Analyze** — [RuleEngine.cs](../src/Puthukkon.Cli/Analysis/RuleEngine.cs) creates one instance of every
   analyzer by reflection (the rule classes plus the table analyzer), keeps those that report a selected rule, and runs
   `compilation.WithAnalyzers(...).GetAnalyzerDiagnosticsAsync()`. `OverridingOptionsProvider` lays CLI and
   `puthukkon.json` options (for example `--mode aggressive`) over the project's own `.editorconfig`, so the analyzer
   code is unchanged. The project's own copy of `puthukkon.json` is left out, because the CLI has already merged it
   with the command line. An analyzer exception fails the run instead of being silently dropped.
5. **Turn diagnostics into findings** — [Scanner.cs](../src/Puthukkon.Cli/Analysis/Scanner.cs). Generated files
   (`obj/`, `*.g.cs`, `*.Designer.cs`, …) and `--exclude` globs are skipped. A multi-targeted project is reported once;
   a finding is fixable only if **every** target framework offers the fix. A file linked into several projects counts
   for the project whose folder it lives in.
6. **Score** — [Scoring.cs](../src/Puthukkon.Cli/Model/Scoring.cs):
   `100 × (1 − weightedFindings / (KLOC × 50))`, clamped to 0–100, with weights warning = 3, suggestion = 1, info = 0.5.
   KLOC counts non-blank lines of hand-written code.
7. **Build the report** — [ReportBuilder.cs](../src/Puthukkon.Cli/Model/ReportBuilder.cs) applies `--severity`, drops
   findings that are in the baseline, and compares with a previous JSON report for `--compare`.
8. **Write** — [Reports/](../src/Puthukkon.Cli/Reports/): console (Spectre.Console), JSON
   ([schema](schemas/report.v1.json)), SARIF 2.1.0 for GitHub code scanning / Azure DevOps, and one self-contained
   HTML file.

For our example, the console report groups by rule, then file
([ConsoleReport.cs](../src/Puthukkon.Cli/Reports/ConsoleReport.cs)), and ends with a summary and the score table:

```
PTK001 Manual JSON read and deserialize → GetFromJsonAsync / ReadFromJsonAsync (1)
  Legacy472.WebApi/PortClient.cs
    25:24 warning Use 'GetFromJsonAsync' instead of reading a string and deserializing it [fix]
```

The JSON report has the same finding as `{ ruleId, severity, file, line, column, endLine, endColumn, message,
fixable, ... }`.

---

## 9. Stage 7 — The CLI: fixing and proving the build

`puthukkon fix Legacy472.sln --rules PTK001` applies fixes across the solution. Fixes are **opt-in per rule**:
`--rules` is required, so there is no "fix everything" button.

```mermaid
sequenceDiagram
    participant U as Developer / CI
    participant FC as FixCommand
    participant G as WorkingTree (git)
    participant FX as Fixer
    participant RE as RuleEngine
    participant P as PTK001 code fix
    participant BV as BuildVerifier
    participant FS as Files on disk

    U->>FC: puthukkon fix Legacy472.sln --rules PTK001
    FC->>G: git status — clean?
    G-->>FC: dirty → stop (unless --allow-dirty)
    FC->>FX: FixAsync(solution, settings)
    loop each selected rule, up to 5 passes
        FX->>RE: analyze (fixable findings only)
        FX->>P: FixDocumentAsync(document, diagnostics)
        P-->>FX: new document text (in memory)
    end
    FX-->>FC: FileChange list (before/after)
    alt --dry-run
        FC-->>U: unified diff, nothing written
    else write
        FC->>FS: write changed files (same encoding and line endings)
        FC->>BV: build solution
        alt build fails
            BV->>BV: build projects in dependency order
            BV->>FS: restore files of each failing project
            BV-->>U: exit 4, list of rolled-back files
        else build passes
            BV-->>U: exit 0
        end
    end
```

The safety nets, in order:

1. **Clean git tree required** — [WorkingTree.cs](../src/Puthukkon.Cli/Fixing/WorkingTree.cs). Every change can be
   reviewed and reverted with git. Outside a repository the CLI warns.
2. **All fixes are computed in memory first** — [Fixer.cs](../src/Puthukkon.Cli/Fixing/Fixer.cs). It re-analyzes after
   each pass (fixing one finding can expose another, such as nested blocking calls), up to 5 passes per rule. It keeps
   the file's encoding and line endings. Nothing is written until all changes are known.
3. **Preview** — `--dry-run` prints a unified diff ([UnifiedDiff.cs](../src/Puthukkon.Cli/Fixing/UnifiedDiff.cs));
   `--interactive` asks per file; `--max-files` limits the batch.
4. **Build verification** — [BuildVerifier.cs](../src/Puthukkon.Cli/Fixing/BuildVerifier.cs) runs `dotnet build`
   (or full `msbuild` for old-style .NET Framework projects on Windows). If the build fails, it builds projects in
   dependency order and rolls back the files of each project that fails, so a project is blamed only for its own
   changes. If something still fails, it rolls back the rest. If the build cannot even start, every change is undone.

The result for our example is the "after" code from §2, plus `using System.Net.Http.Json;`, and `using
Newtonsoft.Json;` removed if nothing else in the file used it.

---

## 10. Stage 8 — CI: gating new legacy code

A legacy estate starts with hundreds of findings. Failing the build on all of them would stop adoption, so the gate
only fails on **new** ones.

```mermaid
flowchart LR
    A["puthukkon baseline Solution.sln<br/>→ .puthukkon-baseline.json<br/>(commit it)"] --> B["Every PR:<br/>puthukkon scan . --baseline .puthukkon-baseline.json<br/>--fail-on new --report sarif"]
    B --> C{"New findings?"}
    C -- no --> D["exit 0 ✓"]
    C -- yes --> E["exit 1 ✗<br/>SARIF annotations on the PR"]
    B --> F["Upload SARIF →<br/>GitHub code scanning / Azure DevOps"]
```

The baseline ([Baseline.cs](../src/Puthukkon.Cli/Model/Baseline.cs)) does not store line numbers. Each entry is a
fingerprint: the first 16 hex characters of SHA-256 over rule ID, file path, and the flagged code with all whitespace
removed, plus a count. So:

- moving code within a file, or reformatting it, does **not** make a finding new;
- a second copy of the same legacy code in the same file **does** (the count goes up);
- findings marked `Sensitive` are fingerprinted without their code, so secrets never reach the baseline file.

`--fail-on any` fails on every finding; `--compare previous.json` gates on the difference to a previous report and
shows a score trend. Ready-made pipelines: [docs/ci/github-actions.yml](ci/github-actions.yml),
[docs/ci/azure-pipelines.yml](ci/azure-pipelines.yml).

Exit codes are the contract with CI: `0` passed, `1` gate failed, `2` invalid arguments, `3` workspace load failure,
`4` fix rolled back, `99` unexpected error ([ExitCodes.cs](../src/Puthukkon.Cli/ExitCodes.cs)).

---

## 11. How a rule is tested

No rule merges without the matrix in [05-testing-strategy.md](05-testing-strategy.md). For PTK001 the tests are in
[tests/Puthukkon.Analyzers.Tests/Http/PTK001Tests.cs](../tests/Puthukkon.Analyzers.Tests/Http/PTK001Tests.cs). They
use `Microsoft.CodeAnalysis.Testing`: the source marks the expected finding inline, and a fix test gives the exact
expected output, including where comments end up:

```csharp
[Fact]
public Task Full_chain_becomes_GetFromJsonAsync() => Fix(
    Wrap("""
        // get it
                var r = await client.GetAsync(url);
                r.EnsureSuccessStatusCode();
                // read it
                var json = await r.Content.ReadAsStringAsync();
                var port = {|PTK001:JsonConvert.DeserializeObject<Port>(json)|}; // done
                return port;
        """),
    Fixed("""
        // get it
                // read it
                var port = await client.GetFromJsonAsync<Port>(url); // done
                return port;
        """));
```

The test layers, from fast to slow:

| Layer | What it proves |
|---|---|
| Analyzer and fix unit tests | Positive, negative, fix, fix-all, against net472 and net10 reference assemblies (with and without packages) |
| Core tests | Capabilities, options and matchers in isolation |
| CLI tests ([tests/Puthukkon.Cli.Tests](../tests/Puthukkon.Cli.Tests/)) | Argument parsing, report snapshots, exit codes, fix + rollback |
| End-to-end ([tests/samples](../tests/samples/)) | scan → fix → build → the sample's own tests pass → rescan shows the findings gone. `Clean10` must report **zero** findings |
| Benchmarks | Each analyzer stays under 2% of compile and analysis time |

---

## 12. How it ships

```mermaid
flowchart LR
    Tag["git tag v1.2.3"] --> Rel["release workflow<br/>.github/workflows/release.yml"]
    Rel --> Test["dotnet test -c Release"]
    Test --> Pack["dotnet pack Package + Cli<br/>version from git tag (MinVer)"]
    Pack --> Val["validate-package.sh<br/>+ smoke-test.sh"]
    Val --> Pub["dotnet nuget push<br/>to nuget.org<br/>(trusted publishing)"]
    Pub --> N1["Acanthus.Puthukkon.Analyzers.nupkg<br/>→ PackageReference in projects"]
    Pub --> N2["Acanthus.Puthukkon.Cli.nupkg<br/>→ dotnet tool install -g Acanthus.Puthukkon.Cli"]
```

The analyzer package is a development dependency (`DevelopmentDependency=true`), contains no lib assets
(`IncludeBuildOutput=false`) and has no dependencies of its own, so it never ends up in the application's output.
Details: [06-packaging-and-release.md](06-packaging-and-release.md).

---

## 13. Where to look when…

| You want to… | Start at |
|---|---|
| Add a new rule | [03-rule-authoring-guide.md](03-rule-authoring-guide.md), then copy an existing rule pair such as PTK001 |
| Know why a rule is silent in a project | The rule's `Start` method: which `capabilities.HasType/HasMember` checks fail |
| Know why there is no light bulb | The analyzer's `Finding(...)` call: the `fix` argument is `null`, and the message suffix says why |
| Change how usings, simplification or formatting work after a fix | [PuthukkonCodeFixProvider.cs](../src/Puthukkon.CodeFixes/Infrastructure/PuthukkonCodeFixProvider.cs), [Usings.cs](../src/Puthukkon.CodeFixes/Infrastructure/Usings.cs) |
| Debug "workspace load failure" | `puthukkon scan … --verbose`, then [Workspaces.cs](../src/Puthukkon.Cli/Analysis/Workspaces.cs) `CheckAsync` |
| Change the score | [Scoring.cs](../src/Puthukkon.Cli/Model/Scoring.cs). Changing the baseline constant makes old scores incomparable |
| Understand a past decision | [docs/adr/](adr/) |

## 14. The guarantees, and the code that keeps them

| Guarantee | Enforced by |
|---|---|
| Runs in .NET Framework 4.7.2 and .NET 10 projects, VS and CLI | netstandard2.0 + pinned Roslyn (ADR-0002) |
| Never suggests an API the project does not have | `CompilationCapabilities` checks in each rule's `Start` (ADR-0003) |
| Never changes behaviour silently | Analyzer sets `Fix` only when safe; fixes with a difference to decide on only in `aggressive` mode, small ones listed on the rule page (ADR-0004) |
| Single fix, fix-all and CLI produce the same code | One `FixDocumentAsync` path (ADR-0005) |
| A fix run never leaves a broken build | `BuildVerifier` rollback; clean git tree check |
| A broken or partial load never passes CI | Strict checks in `Workspaces.CheckAsync`, exit code 3 |
| Same input, same output | No I/O, network or randomness in analyzers; ordinal sorting everywhere in the CLI |
