#!/bin/sh
# Builds the C# side as the export does it, for each computer that players have, and looks whether the code of the game is in it and has been through
# src/Holder, and whether all that the code can ask for is there: some of .NET is left out (src/Holder/not-shipped.txt).
# And whether all of it is quick code. Godot goes on with an export when
# this fails, and the player gets a game without code. One minute.
#   tools/publish_check.sh [RUNTIME ...]
here=$(cd "$(dirname "$0")/.." && pwd)
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT
[ $# -gt 0 ] || set -- osx-arm64 osx-x64 win-x64 linux-x64
for runtime in "$@"; do
    case $runtime in osx-*) system=macos ;; win-*) system=windows ;; *) system=linuxbsd ;; esac
    # As Godot's own export asks for it: ExportRelease, --self-contained and GodotTargetPlatform.
    dotnet publish "$here/game/TidebreakWars.csproj" -c ExportRelease -r "$runtime" --self-contained true -p:GodotTargetPlatform=$system -o "$out/$runtime" -v quiet -nologo > "$out/$runtime.txt" 2>&1 ||
        { echo "FAIL $runtime does not build"; grep -E "error|Unhandled" "$out/$runtime.txt" | sort -u | head -5; bad=1; continue; }
    code="$out/$runtime/TidebreakWars.dll"
    if [ ! -s "$code" ]; then echo "FAIL $runtime has no code of the game"; bad=1
    elif ! grep -q HeldForTheEngine "$code"; then echo "FAIL $runtime has not been through src/Holder"; bad=1
    elif ! grep -q GivenBackFromItsPlace "$out/$runtime/GodotSharp.dll"; then echo "FAIL $runtime has the library of the engine without the repair"; bad=1
    elif ! dotnet "$here/src/Holder/bin/ExportRelease/net10.0/TidebreakWars.Holder.dll" --shipped "$out/$runtime" > "$out/$runtime.txt" 2>&1; then
        echo "FAIL $runtime lacks something that the code can ask for (take it out of src/Holder/not-shipped.txt), or is not as it should be:"; cat "$out/$runtime.txt"; bad=1
    else echo "ok   $runtime: $(ls "$out/$runtime" | wc -l | tr -d ' ') files, $(($(du -sk "$out/$runtime" | cut -f1) / 1000)) MB"; fi
done
[ -z "$bad" ] && echo "PUBLISH PASS"
