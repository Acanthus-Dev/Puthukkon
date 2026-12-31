# Turn rules on and off

Use `puthukkon.json` to choose which rules run, and `.editorconfig` to choose how loudly a rule speaks.

## Choose the rules

Put a `puthukkon.json` next to your solution, or in any folder above your projects:

```json
{
  "$schema": "https://raw.githubusercontent.com/Acanthus-Dev/Puthukkon/main/docs/schemas/puthukkon.schema.json",
  "excludeRules": ["PTK030", "config"]
}
```

This turns off one rule and one whole category. To run only some rules, list them instead:

```json
{
  "rules": ["http", "async", "PTK061"]
}
```

- Without `rules`, every rule runs. `excludeRules` always wins.
- The file works in the editor, in `dotnet build` and in the command line tool.
- Keep it inside your repository. The command line tool does not look above the repository's root folder.
- The command line tool stops at an unknown rule or category. The editor and the build cannot report it and ignore the name, so run `puthukkon scan` once after a change.

`puthukkon rules` lists every rule with its category.

## Change the severity

```ini
[*.cs]
dotnet_diagnostic.PTK020.severity = warning
dotnet_diagnostic.PTK030.severity = none
```

| Severity | Editor | `dotnet build` | `puthukkon scan` |
|---|---|---|---|
| `error` | Yes | Fails the build | Yes |
| `warning` | Yes | Yes | Yes |
| `suggestion` | Yes | No | Yes |
| `none` | No | No | No |

By default, eight rules are warnings and the others are suggestions or info. `puthukkon scan` leaves out the info rules unless you add `--severity info`.

Two rules are off by default, because they are a matter of style or only help during a migration: [PTK109](../rules/PTK109.md) and [PTK191](../rules/PTK191.md). Give them a severity in `.editorconfig` to turn them on.

## Leave out one place

```csharp
#pragma warning disable PTK012 // Reason: this thread must block
Thread.Sleep(10);
#pragma warning restore PTK012
```

Generated code is never reported.

## Use another file

Set the MSBuild property `PuthukkonConfigFile` to the path of another file. It must still be named `puthukkon.json`. The value `none` makes the editor and the build ignore the file.
