# Open Questions

Decisions deferred by the project lead. Claude Code: do not decide these yourself; if a task is blocked by one, note it here and move to the next unblocked task.

| # | Question | Options | Needed by | Status |
|---|---|---|---|---|
| Q1 | Publishing target | Internal Azure Artifacts feed / nuget.org / both | T-111 (first preview release) | **Decided** (2026-12-31): nuget.org, as `Acanthus.Puthukkon.*` with trusted publishing |
| Q2 | Licence | MIT / Apache-2.0 / proprietary internal | T-004 (package metadata) | **Decided** (2026-12-31): MIT |
| Q3 | CI platform | GitHub Actions / Azure Pipelines / both | T-007 | Open — default GitHub Actions (repo is on GitHub) |
| Q4 | Minimum Visual Studio version | VS 2022 17.8+ (Roslyn 4.8) / VS 2022 17.14+ / VS 2026 only | T-002 (Roslyn pin) | Open — default 17.8 |
| Q5 | Default mode shipped in package | conservative / standard | T-004 | Open — default standard |
| Q6 | Pilot solutions for M4 | e.g. port-location API, WPF app | T-406 | Later: the project lead tests on real solutions |
| Q7 | PTK020–022 overlap with CA1510–CA1512 on .NET 8+: report both, or keep PTK silent where the CA rule already reports? | keep both (documented on the rule pages) / only the `?? throw` and `aggressive` cases on .NET 8+ | v1.0.0 | Open — both report |
| Q8 | PTK002 writes `PostAsJsonAsync(url, model, JsonSerializerOptions.Default)` in standard mode, because the short form from the spec changes property names to camelCase | keep / short form with a behaviour note | v1.0.0 | Open — behaviour-preserving form |
| Q9 | Licences of test tools: Verify 33+ and JsonSchema.Net 9+ need a paid licence or a declared exemption | stay on the last MIT versions / declare an exemption / sponsor | next dependency update | Open — pinned to the last MIT versions |
| Q10 | Package signing certificate | buy one / repository signature of nuget.org only | v1.0.0 | **Decided** (2026-12-31): no certificate, repository signature of nuget.org |
| Q11 | PTK191 (MSTest → xUnit asserts) treats collections differently: `Assert.Equal` compares items, `Assert.AreEqual` references. The rule is off by default and documents this | keep / hint only for collections | v1.4 | Open — documented on the rule page |
| Q12 | Release plan for Batches 4–7: the code is ready, but the roadmap plans v1.1 to v1.4 | ship all rules with v1.0 / hold them back per release | v1.0.0 | **Decided** (2026-12-31): all rules ship with v1.0 |
| Q13 | Tier 1b in `rules.json`: how far should the JSON go? Each new key (e.g. `"onlyIfTypeExists"`, `"addPackageNote"`, `"skipObsolete"`) moves more rules out of C#, but makes the file harder to read | no filters, Tier 1b stays C# / a few well-named keys for the common filters / anything more stays C# | T-902 | **Decided** (2026-12-22): a few well-named keys: `skipObsolete`, `onlyIfTypeExists`, `addPackage`. Anything more stays C# |
| Q14 | Should `mode` and `options` in `puthukkon.json` also apply in Visual Studio and the build, like `rules` / `excludeRules` now do? Today the IDE and build take them from `PuthukkonMode` and `.editorconfig`. Code fixes would have to read the file too | CLI only (documented) / everywhere | next minor release | Open — CLI only |
| Q15 | Typos in `puthukkon.json` (`"excludeRules": ["PTK03"]`) are silently ignored in Visual Studio and the build, because an analyzer cannot report errors in an additional file. The CLI reports them | leave it to the CLI / a new info diagnostic (new rule ID) for unknown names | next minor release | Open — CLI reports them |
| Q16 | Visual Studio and the build look for `puthukkon.json` up to the drive root; the CLI stops at the repository root (`.git`). A file above the repository would apply in the IDE but not in the CLI | accept (documented) / make the package stop at `.git` too | next minor release | Open — accepted |
