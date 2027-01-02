#!/usr/bin/env bash
# Packs the modules into artifacts/packages and checks them: what each package says and has, and that games that install
# Hecate.Engine, Hecate.Hosting, both, and Hecate.Testing compile, and get the shaders and the symbols next to their
# program. The ones that need no window also run.
#
# Usage: pack-and-verify.sh [version]
#   version  Version of the packages, such as 2027.1.0-preview. Without it, they are 0.0.0-local.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/../.."
version="${1:-0.0.0-local}"
# MSBuild reads the environment as properties, and the release has its tag there, which is not a version of NuGet.
unset VERSION
packages="$PWD/artifacts/packages"
game="$PWD/artifacts/package-game"

fail() {
  echo "::error::$1" >&2
  exit 1
}

rm -rf "$packages" "$game"
dotnet pack Hecate.slnx -c Release -o "$packages" -p:Version="$version"

# Every module is a package, and nothing else is.
modules=$(find src -maxdepth 1 -name 'Hecate.*' -printf '%f\n' | sort)
expected=$(find src -maxdepth 1 -name 'Hecate.*' -printf "%f.${version}.nupkg\n" | sort)
packed=$(find "$packages" -maxdepth 1 -type f -printf '%f\n' | sort)
if ! difference=$(diff <(echo "$expected") <(echo "$packed")); then
  fail "The packages are not the modules in src: ${difference}"
fi

for module in $modules; do
  package="$packages/$module.$version.nupkg"
  manifest=$(unzip -p "$package" "$module.nuspec")
  entries=$(unzip -Z1 "$package")
  for text in '<authors>Bruno Sales</authors>' '<license type="expression">Zlib</license>' '<icon>icon.png</icon>' \
    '<readme>README.md</readme>' '<projectUrl>https://hecate.baliestri.dev/</projectUrl>' \
    'url="https://github.com/baliestri/hecate-framework"'; do
    grep -Fq "$text" <<<"$manifest" || fail "The manifest of ${module} does not have ${text}."
  done
  if grep -Fq '<description>Package Description</description>' <<<"$manifest"; then
    fail "${module} has no description."
  fi
  for entry in README.md LICENSE.md icon.png "lib/net10.0/$module.dll" "lib/net10.0/$module.xml"; do
    grep -Fxq "$entry" <<<"$entries" || fail "The package of ${module} does not have ${entry}."
  done
done

# The game needs the generators of Roxy, which a dependency leaves out by default.
grep -Eq '<dependency id="Roxy.Entities" version="[^"]+" include="All" />' \
  <(unzip -p "$packages/Hecate.Engine.$version.nupkg" Hecate.Engine.nuspec) ||
  fail "Hecate.Engine must depend on all of Roxy.Entities."

# Games outside the repository. The empty files keep the ones of the root away from it. What it installs stays in its
# own directory, and the packages that the solution already restored are used again.
mkdir -p "$game"
echo '<Project />' | tee "$game/Directory.Build.props" "$game/Directory.Build.targets" >"$game/Directory.Packages.props"
restored=$(dotnet nuget locals global-packages --list)
cat >"$game/NuGet.config" <<XML
<configuration>
  <config>
    <add key="globalPackagesFolder" value="installed" />
  </config>
  <fallbackPackageFolders>
    <add key="restored" value="${restored#*: }" />
  </fallbackPackageFolders>
  <packageSources>
    <clear />
    <add key="modules" value="$packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="modules">
      <package pattern="Hecate.*" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
XML
# Creates a game in a directory with the first example of a page, which is a complete program.
create_game() { # directory page package...
  local directory="$game/$1" page=$2
  shift 2
  mkdir -p "$directory"
  cat >"$directory/Game.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
$(printf "    <PackageReference Include=\"%s\" Version=\"$version\" />\n" "$@")
  </ItemGroup>
</Project>
XML
  awk '/^```csharp$/ { inside = 1; next } /^```$/ && inside { exit } inside' "$page" >"$directory/Program.cs"
}

# The examples of the README and of Testing need no window and print how many meshes the frame has. The others only open
# on Windows.
create_game frame README.md Hecate.Engine
create_game hosted wiki/Hosting.md Hecate.Hosting
create_game window wiki/Getting-Started.md Hecate.Hosting Hecate.Engine
create_game tested wiki/Testing.md Hecate.Testing
for name in frame hosted window tested; do
  dotnet build "$game/$name/Game.csproj" -c Release -o "$game/$name/built"
done

for name in frame tested; do
  printed=$(dotnet "$game/$name/built/Game.dll")
  [[ "$printed" == 1 ]] || fail "The game in ${name} printed '${printed}' instead of 1."
done
dotnet publish "$game/window/Game.csproj" -c Release -r win-x64 --self-contained -o "$game/window/published"

shaders=$(dotnet msbuild src/Hecate.Graphics/Hecate.Graphics.csproj -getItem:Shader |
  jq -r '.Items.Shader[].Identity + ".dxil"' | sort)
symbols=$(find src/Hecate.UI/Symbols -name '*.png' -printf '%f\n' | sort)
for output in frame/built hosted/built window/built window/published; do
  diff <(echo "$shaders") <(find "$game/$output/Shaders" -type f -printf '%f\n' | sort) ||
    fail "The game in ${output} does not have the shaders of Hecate.Graphics."
  # Hecate.Hosting alone does not bring the interface.
  if [[ "$output" == hosted/* ]]; then continue; fi
  diff <(echo "$symbols") <(find "$game/$output/Symbols" -type f -printf '%f\n' | sort) ||
    fail "The game in ${output} does not have the symbols of Hecate.UI."
done

printf 'Verified %s packages at %s.\n' "$(wc -l <<<"$modules")" "$version"
