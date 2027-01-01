#!/bin/sh
# Makes a copy of Godot whose C# library has the repair of src/Holder/Library.cs. The installed Godot stays as it is. See docs/hunt.md.
#   tools/repaired_engine.sh GODOT_FOLDER_OR_APP WHERE_THE_COPY_GOES
# On a Mac the copy loses its internet mark and is signed on this computer. tools/engine.sh, for tools/play.sh, asks before it calls this.
# Then: GODOT=COPY/... tools/test_all.sh FOLDER, or start the game with the copy.
set -e
here=$(cd "$(dirname "$0")/.." && pwd)
from=${1:?which Godot: the folder with the program, or Godot_mono.app} to=${2:?where the copy goes}
[ ! -e "$to" ] || { echo "$to is there already"; exit 1; }
api=$(find "$from" -type d -path "*GodotSharp/Api" | head -1)
[ -n "$api" ] || { echo "No GodotSharp/Api in $from: this is not a Godot with .NET"; exit 1; }
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
dotnet build -v q -o "$work" "$here/src/Holder/TidebreakWars.Holder.csproj" > "$work/log.txt" 2>&1 || { tail -5 "$work/log.txt"; exit 1; }
cp -R "$from" "$to"
for kind in Debug Release; do
    dotnet "$work/TidebreakWars.Holder.dll" --library "$api/$kind/GodotSharp.dll" "$to${api#"$from"}/$kind/GodotSharp.dll" || { rm -rf "$to"; exit 1; }
done
# A Mac starts no app whose files have changed since it was signed: the copy gets a signature of this computer. The mark "came from the internet" goes too, or
# the Mac would ask who made the copy and find nobody. The original was opened before, and only this copy is touched.
case $to in *.app|*.app/) xattr -dr com.apple.quarantine "$to" 2> /dev/null || true; codesign --force --deep --sign - "$to" || { rm -rf "$to"; echo "the Mac did not sign it"; exit 1; };; esac
echo "The copy is in $to"
