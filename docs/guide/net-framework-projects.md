# .NET Framework projects

The analyzers work in .NET Framework 4.7.2 projects and later. What you need depends on the format of the project file.

| Project | Analyzer package | Command line tool |
|---|---|---|
| SDK-style (`<Project Sdk="...">`) | Yes | Yes, on Windows, Linux and macOS |
| Old format with `PackageReference` | Yes | On Windows, with Visual Studio 2022 or its Build Tools |
| Old format with `packages.config` | Move to `PackageReference` first | On Windows, with Visual Studio 2022 or its Build Tools |

For the old format, the Build Tools need the ".NET desktop development" workload. On Linux and macOS, an SDK-style project needs the package `Microsoft.NETFramework.ReferenceAssemblies`.

## Rules follow your references

A rule looks at the APIs your project can use, not at the name of the target framework. It never suggests an API that is missing.

- `ArgumentNullException.ThrowIfNull` does not exist in .NET Framework, so [PTK020](../rules/PTK020.md) stays silent there.
- `GetFromJsonAsync` is available from a package. Without the package, [PTK001](../rules/PTK001.md) gives a hint that names it. With the package, the rule offers its fix.

The language version matters too. Records need C# 9, for example, and .NET Framework projects use C# 7.3 unless you change it.

## Prepare for an upgrade

The rules in the category `upgrade` find code that modern .NET no longer supports or marks as obsolete:

```bash
puthukkon scan MySolution.sln --rules upgrade --severity info
```

Puthukkon does not change target frameworks, project files or `web.config`.

## Projects with several targets

When a project targets several frameworks, a finding is reported once. The command line tool fixes it only if every target can use the new code.
