# Modes

A mode decides which fixes are offered when a rewrite could change behaviour. It does not change which rules run.

| Mode | Fixes |
|---|---|
| `conservative` | The most careful. Also holds back the fixes of [PTK010](../rules/PTK010.md) and [PTK090](../rules/PTK090.md) that `standard` offers |
| `standard` | The default. Leaves out rewrites with a difference you should decide on, such as a lost exception message |
| `aggressive` | Offers those rewrites too. Review each one |

## Small differences to know about

Even in `standard`, new code is not always identical in every detail. For example, `await` throws the original exception where `.Result` threw an `AggregateException`. Such differences are listed under "Behaviour notes" on the rule page. Read that section before you fix a rule in many files.

## Set the mode

In the project file or `Directory.Build.props`, for the editor and the build:

```xml
<PropertyGroup>
  <PuthukkonMode>aggressive</PuthukkonMode>
</PropertyGroup>
```

In `.editorconfig`, for some folders or files. This wins over the property:

```ini
[*.cs]
puthukkon.mode = conservative
```

For the command line tool, in `puthukkon.json` or for one run:

```bash
puthukkon fix MySolution.sln --rules PTK020 --mode aggressive --dry-run
```

`puthukkon init` writes `puthukkon.mode = standard` to `.editorconfig`. If `PuthukkonMode` seems to have no effect, look for that line.

## Other options

These go in `.editorconfig`:

| Option | Values | Effect |
|---|---|---|
| `puthukkon.json.target` | `system_text_json`, `keep_newtonsoft` | Offers the fix of [PTK050](../rules/PTK050.md), or silences the rule |
| `puthukkon.mvvm.style` | `field` (default), `partial_property` | The style that [PTK040](../rules/PTK040.md) writes |
| `puthukkon.http.prefer_factory` | `true` (default), `false` | Whether [PTK003](../rules/PTK003.md) recommends `IHttpClientFactory` or a shared client |
