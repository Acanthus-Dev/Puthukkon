#!/usr/bin/env bash
# Installs the packed analyzer and tool from a folder and checks that both really work.
set -euo pipefail

packages="$(cd "${1:?usage: smoke-test.sh <folder with packages>}" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
export NUGET_PACKAGES="$work/cache"

version_of() { basename "$(ls "$packages/$1".[0-9]*.nupkg | sort -V | tail -1)" .nupkg | sed "s/^$1\.//"; }

mkdir "$work/app"
cat > "$work/nuget.config" <<XML
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
XML
cat > "$work/app/app.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Acanthus.Puthukkon.Analyzers" Version="$(version_of Acanthus.Puthukkon.Analyzers)" PrivateAssets="all" />
  </ItemGroup>
</Project>
XML
cat > "$work/app/App.cs" <<'CS'
using System;
using System.Threading;
using System.Threading.Tasks;

public class App
{
    public async Task Run(object value)
    {
        if (value == null)
            throw new ArgumentNullException(nameof(value), "custom");
        await Task.Yield();
        Thread.Sleep(1);
    }
}
CS

cd "$work/app"
output="$(dotnet build 2>&1)" || { echo "$output"; exit 1; }
grep -q "warning PTK012" <<<"$output" || { echo "$output"; echo "error: the package reported nothing" >&2; exit 1; }
echo "ok: analyzer package"

# The mode property decides whether the fix that loses the custom message is offered.
printf 'root = true\n[*.cs]\ndotnet_diagnostic.PTK020.severity = warning\n' > .editorconfig
for mode in standard aggressive; do
  output="$(dotnet build --no-incremental -p:PuthukkonMode=$mode 2>&1)" || { echo "$output"; exit 1; }
  finding="$(grep "warning PTK020" <<<"$output" | head -1)"
  [ -n "$finding" ] || { echo "$output"; echo "error: PTK020 was not reported" >&2; exit 1; }
  if grep -q "no automatic fix" <<<"$finding"; then actual=standard; else actual=aggressive; fi
  [ "$actual" = "$mode" ] || { echo "$finding"; echo "error: PuthukkonMode=$mode has no effect" >&2; exit 1; }
done
echo "ok: PuthukkonMode"

dotnet tool install Acanthus.Puthukkon.Cli --version "$(version_of Acanthus.Puthukkon.Cli)" --tool-path "$work/tool" --configfile "$work/nuget.config" > /dev/null
output="$("$work/tool/puthukkon" scan .)"
grep -q "PTK012" <<<"$output" || { echo "$output"; echo "error: the tool reported nothing" >&2; exit 1; }
"$work/tool/puthukkon" fix . --rules PTK012 --allow-dirty > /dev/null
grep -q "await Task.Delay(1);" App.cs || { echo "error: the tool did not fix the file" >&2; exit 1; }
echo "ok: command line tool"
