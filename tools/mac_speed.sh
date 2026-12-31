#!/bin/sh
# One speed test on the computer of a player, in less than five minutes, and what it found in three lines: tools/mac_speed.sh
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
log=../speed-report.txt
rm -f "$report" "$log"
echo "The test runs for about three minutes, five at most. Please leave the window alone."
"$GODOT" --path game "$@" -- --speedtest --quit > "$log" 2>&1 &
game=$!
# On a very large screen the game ends and begins again by itself, twice: then the report is what tells that it is over.
waited=0
while [ $waited -lt "${LIMIT:-290}" ]; do
    [ -s "$report" ] && ! kill -0 $game 2> /dev/null && break
    sleep 1; waited=$((waited + 1))
done
kill $game 2> /dev/null && echo "The test was stopped after five minutes. What it had measured until then:"
[ -s "$report" ] && cp "$report" "$log"
python3 tools/speed_tables.py --short "$log"
