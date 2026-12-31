# Command line

`puthukkon` works on a solution, a project or a folder. This page shows the common tasks. The [CLI reference](../04-cli-spec.md) lists every option and exit code.

## Scan

```bash
puthukkon scan MySolution.sln
```

Restore the solution first. The tool stops if a project cannot be loaded, because a partial scan would look like clean code.

```
PTK021 Manual empty-string guard → ThrowIfNullOrEmpty / ThrowIfNullOrWhiteSpace (1)
  Modern10.WebApi/PortService.cs
    10:9 suggestion Use ArgumentException.ThrowIfNullOrWhiteSpace for 'country' [fix]
```

`[fix]` marks the findings that `puthukkon fix` can rewrite.

| To | Add |
|---|---|
| Look at some rules only | `--rules http,PTK010` |
| See the info rules too | `--severity info` |
| Leave out files | `--exclude "**/Migrations/**"` |
| Look at some projects only | `--project "src/*"` |

## Write a report

```bash
puthukkon scan MySolution.sln --report console,html,json,sarif
```

The files go to the folder `puthukkon-report`. The HTML report is a single file that you can share. SARIF is for GitHub code scanning and Azure DevOps.

Reports contain file paths and pieces of your code. Keep that in mind before you share one outside your team.

## Follow your progress

```bash
puthukkon score MySolution.sln
puthukkon scan MySolution.sln --compare last-month.json
```

The score goes from 0 to 100. It weighs the findings against the amount of code: a warning counts 3, a suggestion 1 and an info finding 0.5. One warning for every 60 lines already gives 0, so use the score to see a trend, and not to judge a project.

`--compare` takes an earlier JSON report and shows which findings are new, fixed or still there.

## Keep the settings in a file

Options you use every time can go in `puthukkon.json`:

```json
{
  "mode": "standard",
  "exclude": ["**/Migrations/**"],
  "baseline": ".puthukkon-baseline.json",
  "failOn": "new"
}
```

Options on the command line win over the file. An unknown key is an error.
