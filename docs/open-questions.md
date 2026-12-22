# Open Questions

Decisions deferred by the project lead. Claude Code: do not decide these yourself; if a task is blocked by one, note it here and move to the next unblocked task.

| # | Question | Options | Needed by | Status |
|---|---|---|---|---|
| Q1 | Publishing target | Internal Azure Artifacts feed / nuget.org / both | T-111 (first preview release) | Open |
| Q2 | Licence | MIT / Apache-2.0 / proprietary internal | T-004 (package metadata) | Open — MIT placeholder |
| Q3 | CI platform | GitHub Actions / Azure Pipelines / both | T-007 | Open — default GitHub Actions (repo is on GitHub) |
| Q4 | Minimum Visual Studio version | VS 2022 17.8+ (Roslyn 4.8) / VS 2022 17.14+ / VS 2026 only | T-002 (Roslyn pin) | Open — default 17.8 |
| Q5 | Default mode shipped in package | conservative / standard | T-004 | Open — default standard |
| Q6 | Pilot solutions for M4 | e.g. port-location API, WPF app | T-406 | Open |
| Q7 | PTK020–022 overlap with CA1510–CA1512 on .NET 8+: report both, or keep PTK silent where the CA rule already reports? | keep both (documented on the rule pages) / only the `?? throw` and `aggressive` cases on .NET 8+ | v1.0.0 | Open — both report |
| Q8 | PTK002 writes `PostAsJsonAsync(url, model, JsonSerializerOptions.Default)` in standard mode, because the short form from the spec changes property names to camelCase | keep / short form with a behaviour note | v1.0.0 | Open — behaviour-preserving form |
| Q9 | Licences of test tools: Verify 33+ and JsonSchema.Net 9+ need a paid licence or a declared exemption | stay on the last MIT versions / declare an exemption / sponsor | next dependency update | Open — pinned to the last MIT versions |
| Q10 | Package signing certificate | buy one / repository signature of nuget.org only | v1.0.0 | Open |
| Q11 | PTK191 (MSTest → xUnit asserts) treats collections differently: `Assert.Equal` compares items, `Assert.AreEqual` references. The rule is off by default and documents this | keep / hint only for collections | v1.4 | Open — documented on the rule page |
| Q12 | Release plan for Batches 4–7: the code is ready, but the roadmap plans v1.1 to v1.4 | ship all rules with v1.0 / hold them back per release | v1.0.0 | Open — all rules are in the package |
