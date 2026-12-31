#!/bin/sh
# One speed test on the computer of a player, in about three minutes, and what it found in three lines: tools/mac_speed.sh
# It builds what is here and fetches nothing. Nothing else should run meanwhile; leave the window alone. The whole report: speed-report.txt beside this repository.
cd "$(dirname "$0")/.." || exit 1
[ -n "$GODOT" ] || GODOT="$HOME/Godot48/Godot_mono.app/Contents/MacOS/Godot"
[ -x "$GODOT" ] || { echo "Godot 4.8 .NET is not at $GODOT. Set GODOT to its path."; exit 1; }
wrong=$(dotnet build game/TidebreakWars.csproj -v q 2>&1 | grep " error ")
[ -z "$wrong" ] || { echo "$wrong"; echo "The game does not build."; exit 1; }
"$GODOT" --headless --path game --import > /dev/null 2>&1
export DOTNET_TC_QuickJitForLoops=0 DOTNET_GCGen0MaxBudget=400000
case "$(uname)" in
    Darwin) report="$HOME/Library/Application Support/Godot/app_userdata/Tidebreak Wars Tide Test/speed-test.txt";;
    *) report="${XDG_DATA_HOME:-$HOME/.local/share}/godot/app_userdata/Tidebreak Wars Tide Test/speed-test.txt";;
esac
rm -f "$report"
echo "The test runs for about two minutes. Please leave the window alone."
"$GODOT" --path game "$@" -- --speedtest --quit > /dev/null 2>&1
# On a very large screen the game ends and begins again by itself, twice.
waited=0
while { [ ! -s "$report" ] || pgrep -f -- "--path game.*--speedtest" > /dev/null; } && [ $waited -lt 180 ]; do sleep 2; waited=$((waited + 2)); done
[ -s "$report" ] || { echo "The test wrote no report."; exit 1; }
cp "$report" ../speed-report.txt
python3 tools/speed_tables.py --short "$report"
