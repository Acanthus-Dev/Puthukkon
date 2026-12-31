# 06 — Packaging & Release

## Packages

| Package ID | Type | Contents |
|---|---|---|
| `Puthukkon.Analyzers` | Analyzer NuGet (`DevelopmentDependency`) | `analyzers/dotnet/cs/Puthukkon.Analyzers.dll`, `Puthukkon.CodeFixes.dll`, `Puthukkon.Core.dll`; `build/Puthukkon.Analyzers.props`; `buildTransitive/` same; README; icon |
| `Puthukkon.Cli` | .NET tool (`PackAsTool`, `ToolCommandName=puthukkon`) | CLI + its own copy of analyzer assemblies |

Later (v2+): `Puthukkon.Rules.<Pack>` for optional/team rule packs (see ADR-0004 when written).

## `Puthukkon.Package.csproj` essentials

```xml
<PropertyGroup>
  <TargetFramework>netstandard2.0</TargetFramework>
  <IncludeBuildOutput>false</IncludeBuildOutput>
  <SuppressDependenciesWhenPacking>true</SuppressDependenciesWhenPacking>
  <DevelopmentDependency>true</DevelopmentDependency>
  <NoPackageAnalysis>true</NoPackageAnalysis>
  <PackageId>Puthukkon.Analyzers</PackageId>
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

1. Create an API key on nuget.org with the scope *Push new packages and package versions* and the glob pattern `Puthukkon.*`.
2. Add it on GitHub as the secret `NUGET_API_KEY` of the environment `release`. Without it, a tag only builds the packages.
3. Make the repository public. Rule help links and the project page point to it.

## Signing & trust

- Strong-name assemblies (key in repo is acceptable for strong naming — it is not a security boundary).
- No code-signing certificate of our own. nuget.org signs every package it accepts, which shows where it came from and that it was not changed.
- Deterministic builds + SourceLink + symbols package (`.snupkg`).

## Repo hygiene files

`LICENSE` (MIT), `CHANGELOG.md` (Keep a Changelog), `CONTRIBUTING.md`, `SECURITY.md`, `.editorconfig`, `Directory.Build.props` (shared settings), `Directory.Packages.props` (central package management), `global.json` (SDK pin), `.github/workflows/*.yml` or `azure-pipelines.yml`.
