# CI gate

The gate fails a build when someone adds legacy code. Findings that already exist do not fail it, so you can start today and clean up later.

## Record what exists

```bash
dotnet restore MySolution.sln
puthukkon baseline MySolution.sln
```

This writes `.puthukkon-baseline.json` next to the solution. Commit it.

## Fail on new findings

```bash
puthukkon scan MySolution.sln --baseline .puthukkon-baseline.json --fail-on new
```

| Exit code | Meaning |
|---|---|
| 0 | No new findings |
| 1 | There are new findings |
| 3 | The solution could not be loaded, for example because it was not restored |

The gate looks at warnings and suggestions. `--severity warning` makes it look at warnings only.

## What counts as new

The baseline remembers the rule, the file and the flagged code, but no line numbers.

- Moving code inside a file, or formatting it, is not new.
- A second copy of the same code in the same file is new.
- Renaming or moving a file makes its findings new. Write the baseline again after such a change.

Write the baseline again after a clean-up too. Otherwise the old patterns could come back unnoticed.

## GitHub Actions

```yaml
- uses: actions/checkout@v5
- uses: actions/setup-dotnet@v5
  with:
    dotnet-version: 10.0.x
- run: dotnet tool install -g Acanthus.Puthukkon.Cli --prerelease
- run: dotnet restore
- run: puthukkon scan . --baseline .puthukkon-baseline.json --fail-on new
```

The [complete workflow](../ci/github-actions.yml) also shows the findings on the changed lines of a pull request.

## Azure Pipelines

```yaml
- task: UseDotNet@2
  inputs:
    packageType: sdk
    version: 10.0.x
- script: dotnet tool install -g Acanthus.Puthukkon.Cli --prerelease
- script: dotnet restore
- script: puthukkon scan . --baseline .puthukkon-baseline.json --fail-on new
```

The [complete pipeline](../ci/azure-pipelines.yml) also publishes the reports.

Pin the version of the tool with `--version` instead of `--prerelease`. A new version can bring new rules, and their findings would fail the gate.
