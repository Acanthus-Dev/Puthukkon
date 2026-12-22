# Contributing

## Build and test

You need the .NET 10 SDK. Everything runs on Windows, Linux and macOS.

```bash
dotnet build
dotnet test                                                    # all tests, about a minute
dotnet test --project tests/Puthukkon.Analyzers.Tests          # rules only
dotnet format --verify-no-changes
dotnet run --project tests/Puthukkon.Benchmarks -c Release -- --budget
```

The first test run downloads reference assemblies and packages from nuget.org.

`tests/Puthukkon.Cli.Tests` runs real builds on copies of `tests/samples`. The tests of the .NET Framework sample only run on Windows; on other systems the sample is scanned, fixed and built.

Reports are compared with snapshots in `tests/Puthukkon.Cli.Tests/Snapshots`. After an intended change, review the `*.received.*` files and rename them to `*.verified.*`.

## Add or change a rule

Follow the [rule authoring guide](docs/03-rule-authoring-guide.md). In short: check the overlap with built-in analyzers, write the spec, then analyzer, fix, tests and rule page. `RuleConsistencyTests` fails when catalog, descriptors, docs and release notes disagree.

A fix has to compile and keep the behaviour of the code. If it cannot, it is a hint, or it is only offered in `aggressive` mode with a behaviour note on the rule page.

## Report a false positive

Open an issue with the smallest code that shows it, the target framework and the rule ID. Every confirmed false positive becomes a test.

## Commits

[Conventional Commits](https://www.conventionalcommits.org/): `fix(PTK010): ...`, `feat(cli): ...`, `docs: ...`. One topic per pull request, with a line in `CHANGELOG.md`.
