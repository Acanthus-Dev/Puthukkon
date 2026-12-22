# 05 — Testing Strategy

## Layers

| Layer | Project | What | Runs on |
|---|---|---|---|
| Unit — analyzers | `Puthukkon.Analyzers.Tests` | Diagnostics on in-memory source | any OS |
| Unit — code fixes | `Puthukkon.Analyzers.Tests` | Before/after source, fix-all | any OS |
| Unit — core | `Puthukkon.Analyzers.Tests/Core` | Capabilities, options, pattern helpers | any OS |
| CLI | `Puthukkon.Cli.Tests` | Arg parsing, reports, exit codes, fix + rollback | any OS (SDK-style samples) / Windows (net472 samples) |
| End-to-end | `tests/samples/*` | Real legacy solutions: scan → fix → build → test | CI matrix |
| Performance | `tests/Puthukkon.Benchmarks` | Analyzer time on benchmark solution | nightly |

## Tooling

- xUnit v3
- `Microsoft.CodeAnalysis.CSharp.Analyzer.Testing` + `Microsoft.CodeAnalysis.CSharp.CodeFix.Testing` with `DefaultVerifier` (the framework-specific `.XUnit` verifier packages are obsolete).
- Thin wrappers in the test project: `CSharpAnalyzerVerifier<TAnalyzer>` and `CSharpCodeFixVerifier<TAnalyzer, TFix>` that set defaults (language version, reference assemblies, extra packages).

## Reference assembly matrix

Every rule's tests run against at least:

| Target | `ReferenceAssemblies` |
|---|---|
| .NET Framework 4.7.2 | `ReferenceAssemblies.NetFramework.Net472.Default` |
| .NET Framework 4.7.2 + packages | `.AddPackages([new PackageIdentity("System.Net.Http.Json", "x.y.z"), ...])` |
| .NET 8 | `ReferenceAssemblies.Net.Net80` |
| .NET 10 | `ReferenceAssemblies.Net.Net100` if available in the testing package version; otherwise a custom `ReferenceAssemblies("net10.0", new PackageIdentity("Microsoft.NETCore.App.Ref", "10.0.x"), ...)` |

Packages commonly added in tests: `Newtonsoft.Json`, `System.Net.Http.Json`, `CommunityToolkit.Mvvm`, `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.Http`, `System.Configuration.ConfigurationManager`.

> Pin package versions in one place (`tests/TestPackages.cs`) so tests are reproducible offline once the NuGet cache is warm.

## Per-rule matrix

See `docs/03-rule-authoring-guide.md` §5 — 9 required test kinds.

## End-to-end samples (`tests/samples/`)

| Sample | Contents |
|---|---|
| `Legacy472.WebApi` | .NET Framework 4.7.2 Web API: manual HttpClient JSON, ConfigurationManager, ADO.NET, `.Result`, null guards |
| `Legacy472.Wpf` | WPF MVVM with hand-written INPC + RelayCommand |
| `Modern10.WebApi` | .NET 10 Web API with older patterns copied in |
| `Modern10.Wpf` | .NET 10 WPF with CommunityToolkit.Mvvm present |
| `Clean10` | Already-modern code → must produce **zero** findings (false-positive guard) |

E2E test: `scan` (snapshot JSON report) → `fix --rules <all fixable> --mode standard` → `dotnet build` must succeed → sample's own unit tests must pass → re-scan shows fixed findings gone.

Snapshot testing with `Verify` for JSON/console reports.

## Coverage & gates

- Line coverage ≥ 85% on `Puthukkon.Core`, `Analyzers`, `CodeFixes`.
- `Clean10` sample: 0 findings (hard gate).
- E2E: 0 build breaks after fix (hard gate).
- Benchmarks: regression > 20% fails nightly.

## CI matrix

| Job | OS | Runs |
|---|---|---|
| build-test | ubuntu-latest | build, unit tests, SDK-style E2E, format check |
| windows-e2e | windows-latest | net472 E2E + CLI on non-SDK projects |
| pack | ubuntu-latest | pack, validate package layout (`dotnet-validate` / custom check) |
| nightly-bench | ubuntu-latest | benchmarks |
