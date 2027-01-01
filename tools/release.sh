#!/bin/bash
# Builds the game for Mac, Windows and Linux, packs it and puts it on the releases page of GitHub.
#   tools/release.sh            builds and packs everything into build/, then asks before it publishes
#   tools/release.sh --build    only builds and packs
# It needs the .NET SDK, Godot 4.8 (.NET) with its export templates, and for the last step gh (brew install gh, then gh auth login).
# The version stands in game/project.godot, the text of the release in docs/releases/VERSION.md: the first line is its title.
set -e
cd "$(dirname "$0")/.."
fail() { echo; echo "STOPPED: $*"; exit 1; }

godot=${GODOT:-}
for place in "$HOME/Godot48/Godot_mono.app/Contents/MacOS/Godot" /Applications/Godot_mono.app/Contents/MacOS/Godot; do [ -n "$godot" ] || { [ -x "$place" ] && godot=$place; } || true; done
[ -x "$godot" ] || fail "Godot was not found. Say where it is: GODOT=/path/to/Godot tools/release.sh"
version=$(sed -n 's/^config\/version="\(.*\)"$/\1/p' game/project.godot)
[ "$(grep -c "^application/.*version=\"$version\"$" game/export_presets.cfg)" = 4 ] || fail "game/export_presets.cfg has another version: each of the two Macs has it twice"
text=docs/releases/$version.md
[ -f "$text" ] || fail "$text is missing"
[ -z "$(git status --porcelain --untracked-files=no)" ] || fail "there are changes that are not in git: git status shows them"
commit=$(git rev-parse HEAD)
title=$(sed -n '1s/^# *//p' "$text")
echo "Version $version of commit $(git rev-parse --short HEAD): $title"

out=build/release-$version
rm -rf "$out"
mkdir -p "$out/windows" "$out/linux"
step() { echo "$(date +%H:%M)  $1"; }
export_for() { # NAME FILE
    step "$1"
    "$godot" --headless --path game --export-release "$1" "../$out/$2" > "$out/$1.log" 2>&1 || { tail -20 "$out/$1.log"; fail "the build for $1 did not work. All of it: $out/$1.log"; }
    grep -q '^Tight: [1-9]' "$out/$1.log" || fail "the models of $1 were not packed: is the add-on game/addons/tight switched on? All of it: $out/$1.log"
    [ -s "$out/$2" ] || { tail -20 "$out/$1.log"; fail "the build for $1 left no file. Are the export templates there? All of it: $out/$1.log"; }
}
step "code"
dotnet build -v q game/TidebreakWars.csproj > "$out/code.log" 2>&1 || { grep -E "error" "$out/code.log" | head; fail "the code does not build"; }
# Godot goes on with an export when this fails, and the game would come out without its code.
step "code for players"
tools/publish_check.sh > "$out/publish.log" 2>&1 || { tail -8 "$out/publish.log"; fail "the code for players does not build. All of it: $out/publish.log"; }
step "models and pictures (some minutes the first time)"
import() { tools/fresh_shaders.sh; "$godot" --headless --path game --import > "$out/import.log" 2>&1 || fail "the import did not work: $out/import.log"; }
import
# Pictures come out of Godot larger than they need to be: docs/download.md. 3: they were made in another way before, and have to come from Godot once more.
step "pictures for the download (ten minutes or more the first time)"
smaller() { dotnet run -c Release --project src/Pictures -- game > "$out/pictures.log" 2>&1; }
smaller || { [ $? = 3 ] && import && smaller; } || { tail -8 "$out/pictures.log"; fail "the pictures could not be made smaller. All of it: $out/pictures.log"; }
# One for each kind of Mac: together they would carry the engine and .NET twice. docs/download.md
export_for "macOS Apple" "TidebreakWars-$version-mac-apple.zip"
export_for "macOS Intel" "TidebreakWars-$version-mac-intel.zip"
export_for Windows windows/TidebreakWars.exe
export_for Linux linux/TidebreakWars.x86_64
step "packing"
# A first start that was broken off would keep the game from starting ever again.
for program in "$out/windows/TidebreakWars.exe" "$out/linux/TidebreakWars.x86_64"; do python3 tools/note_last.py "$program" || fail "the list of files in $program could not be put in order"; done
zip -q -9 -j "$out/TidebreakWars-$version-windows.zip" "$out/windows/TidebreakWars.exe"
zip -q -9 -j "$out/TidebreakWars-$version-linux.zip" "$out/linux/TidebreakWars.x86_64"
rm -r "$out/windows" "$out/linux"
sed 1d "$text" > "$out/text.md"
ls -lh "$out"/*.zip
python3 tools/download.py check "$out" 2>&1 | tee "$out/download.log" || true
[ "${1:-}" = --build ] && exit 0

echo
echo "Unzip $out/TidebreakWars-$version-mac-$([ "$(uname -m)" = x86_64 ] && echo intel || echo apple).zip and start the game once before you answer."
printf "Put version %s on the releases page now? (yes/no) " "$version"
read -r answer
[ "$answer" = yes ] || { echo "Nothing was published. The files stay in $out."; exit 0; }
command -v gh > /dev/null || fail "gh is missing: brew install gh, then gh auth login. The files stay in $out"
git fetch -q origin main
git merge-base --is-ancestor "$commit" origin/main || fail "this commit is not in main on GitHub"
step "sending (some minutes)"
gh release create "v$version" "$out/TidebreakWars-$version-mac-apple.zip" "$out/TidebreakWars-$version-mac-intel.zip" "$out/TidebreakWars-$version-windows.zip" "$out/TidebreakWars-$version-linux.zip" --target "$commit" --title "$title" --notes-file "$out/text.md" --prerelease
