# 06 — Packaging & Release

## Packages

| Package ID | Type | Contents |
|---|---|---|
| `Acanthus.Puthukkon.Analyzers` | Analyzer NuGet (`DevelopmentDependency`) | `analyzers/dotnet/cs/Puthukkon.Analyzers.dll`, `Puthukkon.CodeFixes.dll`, `Puthukkon.Core.dll`; `build/Acanthus.Puthukkon.Analyzers.props`; `buildTransitive/` same; README; icon |
| `Acanthus.Puthukkon.Cli` | .NET tool (`PackAsTool`, `ToolCommandName=puthukkon`) | CLI + its own copy of analyzer assemblies |

Later (v2+): `Acanthus.Puthukkon.Rules.<Pack>` for optional/team rule packs (see ADR-0004 when written).

## `Puthukkon.Package.csproj` essentials

```xml
<PropertyGroup>
  <TargetFramework>netstandard2.0</TargetFramework>
  <IncludeBuildOutput>false</IncludeBuildOutput>
  <SuppressDependenciesWhenPacking>true</SuppressDependenciesWhenPacking>
  <DevelopmentDependency>true</DevelopmentDependency>
  <NoPackageAnalysis>true</NoPackageAnalysis>
  <PackageId>Acanthus.Puthukkon.Analyzers</PackageId>
  <PackageTags>roslyn;analyzer;codefix;modernization;refactoring;dotnet</PackageTags>
  <PackageReadmeFile>README.md</PackageReadmeFile>
  <PackageLicenseExpression>MIT</PackageLicenseExpression>
</PropertyGroup>
<ItemGroup>
  <None Include="$(OutputPath)\Puthukkon.Analyzers.dll" Pack="true" PackagePath="analyzers/dotnet/cs" />
  <None Include="$(OutputPath)\Puthukkon.CodeFixes.dll" Pack="true" PackagePath="analyzers/dotnet/cs" />
  <None Include="$(OutputPath)\Puthukkon.Core.dll"      Pack="true" PackagePath="analyzers/dotnet/cs" />
</ItemGroup>
```

(Exact item paths finalized in backlog task T-004.)

## Versioning

- SemVer 2. `MinVer` (git-tag based) for version numbers.
- **Major**: removal of a rule, change of default severity upward, Roslyn minimum bump.
- **Minor**: new rules (new rules ship as `suggestion` or lower by default in minor releases to avoid surprise build breaks), new CLI features.
- **Patch**: bug fixes, false-positive fixes.
- `AnalyzerReleases.Shipped.md` updated at each release (RS2007/RS2008 compliance).

## Release flow

1. Merge to `main` → CI builds `-alpha.N` packages and keeps them as build artifacts.
2. Tag `vX.Y.Z-preview.N` → publish preview.
3. Tag `vX.Y.Z` → publish stable, create GitHub release with CHANGELOG section.
4. Move `AnalyzerReleases.Unshipped.md` entries to `Shipped.md` in the release PR.

## Publishing target

nuget.org. `release.yml` publishes when a `v*` tag is pushed. One-time setup:

1. Make the repository public. Rule help links and the project page point to it.
2. On GitHub, create the environment `release` and give it the variable `NUGET_USER`: the nuget.org user name (not the email address) of the person who creates the policy. Without it, a tag only builds the packages.
3. On nuget.org, open *Trusted Publishing* and add a policy: package owner = the account or organization that owns `Acanthus.*`, repository owner `Acanthus-Dev`, repository `Puthukkon`, workflow file `release.yml`, environment `release`.

There is no API key to store or renew: each release gets a short-lived one through GitHub's identity token.

The packages have the prefix `Acanthus.`. The assemblies and namespaces keep their name `Puthukkon.*`.

## Signing & trust

- Strong-name assemblies (key in repo is acceptable for strong naming — it is not a security boundary).
- No code-signing certificate of our own. nuget.org signs every package it accepts, which shows where it came from and that it was not changed.
- Deterministic builds + SourceLink + symbols package (`.snupkg`).

## Repo hygiene files

`LICENSE` (MIT), `CHANGELOG.md` (Keep a Changelog), `CONTRIBUTING.md`, `SECURITY.md`, `.editorconfig`, `Directory.Build.props` (shared settings), `Directory.Packages.props` (central package management), `global.json` (SDK pin), `.github/workflows/*.yml` or `azure-pipelines.yml`.
