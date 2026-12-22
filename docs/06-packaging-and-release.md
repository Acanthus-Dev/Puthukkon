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

(Exact item paths finalized in backlog task T-004; licence is a placeholder pending decision — see open questions.)

## Versioning

- SemVer 2. `MinVer` (git-tag based) for version numbers.
- **Major**: removal of a rule, change of default severity upward, Roslyn minimum bump.
- **Minor**: new rules (new rules ship as `suggestion` or lower by default in minor releases to avoid surprise build breaks), new CLI features.
- **Patch**: bug fixes, false-positive fixes.
- `AnalyzerReleases.Shipped.md` updated at each release (RS2007/RS2008 compliance).

## Release flow

1. Merge to `main` → CI builds `-alpha.N` packages to the internal feed (feed TBD).
2. Tag `vX.Y.Z-preview.N` → publish preview.
3. Tag `vX.Y.Z` → publish stable, create GitHub release with CHANGELOG section.
4. Move `AnalyzerReleases.Unshipped.md` entries to `Shipped.md` in the release PR.

## Publishing target

**Decision deferred** (internal Azure Artifacts feed vs nuget.org). CI is written with a `NUGET_FEED_URL` + `NUGET_API_KEY` secret so either works.

## Signing & trust

- Strong-name assemblies (key in repo is acceptable for strong naming — it is not a security boundary).
- Package signing with a code-signing certificate when publishing to nuget.org (decision with publishing target).
- Deterministic builds + SourceLink + symbols package (`.snupkg`).

## Repo hygiene files

`LICENSE` (TBD), `CHANGELOG.md` (Keep a Changelog), `CONTRIBUTING.md`, `SECURITY.md`, `.editorconfig`, `Directory.Build.props` (shared settings), `Directory.Packages.props` (central package management), `global.json` (SDK pin), `.github/workflows/*.yml` or `azure-pipelines.yml`.
