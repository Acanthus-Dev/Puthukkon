#!/usr/bin/env bash
# Checks the layout of the analyzer package: the three assemblies in analyzers/dotnet/cs, nothing in lib.
set -euo pipefail

package="${1:?usage: validate-package.sh <Acanthus.Puthukkon.Analyzers.nupkg>}"
files="$(unzip -Z1 "$package")"

fail() { echo "error: $1" >&2; exit 1; }

for assembly in Puthukkon.Analyzers Puthukkon.CodeFixes Puthukkon.Core; do
  grep -qx "analyzers/dotnet/cs/$assembly.dll" <<<"$files" || fail "$assembly.dll is missing"
done

[ "$(grep -c '\.dll$' <<<"$files")" -eq 3 ] || fail "unexpected assemblies in the package"
! grep -q '^lib/' <<<"$files" || fail "the package must not contain lib/"

for folder in build buildTransitive; do
  grep -qx "$folder/Acanthus.Puthukkon.Analyzers.targets" <<<"$files" || fail "$folder targets are missing"
  for mode in conservative standard aggressive; do
    grep -qx "$folder/config/puthukkon.$mode.globalconfig" <<<"$files" || fail "$folder $mode config is missing"
  done
done

! unzip -p "$package" '*.nuspec' | grep -q '<dependency ' || fail "the package must not have dependencies"
echo "ok: $package"
