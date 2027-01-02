#!/bin/sh
# Fetches what is new, builds the game and starts it from the repository: tools/play.sh
# What comes behind it goes to the game. GODOT is the path of the Godot program, if it is not ~/Godot48.
cd "$(dirname "$0")/.." || exit 1
[ -n "$GODOT" ] || GODOT="$HOME/Godot48/Godot_mono.app/Contents/MacOS/Godot"
[ -x "$GODOT" ] || { echo "Godot 4.8 .NET is not at $GODOT. Set GODOT to its path."; exit 1; }
git pull --ff-only || echo "Nothing new was fetched; what is here is started."
wrong=$(dotnet build game/TidebreakWars.csproj -v q 2>&1 | grep " error ")
[ -z "$wrong" ] || { echo "$wrong"; echo "The game does not build."; exit 1; }
tools/fresh_shaders.sh > /dev/null
"$GODOT" --headless --path game --import > /dev/null 2>&1
# The C# library of Godot can lose something, very rarely, and the game ends by itself. A copy with the repair that players have is started: made once, beside the original.
# A Mac asks before the first copy is made. AS_IT_COMES=1 tools/play.sh takes Godot as it is, ASK=1 tools/play.sh asks once more.
repaired=$(tools/engine.sh "$GODOT") && [ -x "$repaired" ] && GODOT=$repaired
# Three settings of .NET that a downloaded game has in its own file. From the repository Godot takes its own file instead, so they come from here:
# the program is translated well before the battle and not again in the middle of it, memory is tidied up in small pieces (4 MB, hexadecimal),
# and not all of it at once when other programs fill the computer (from 97 percent on, hexadecimal too).
export DOTNET_TC_QuickJit=0 DOTNET_GCGen0MaxBudget=400000 DOTNET_GCHighMemPercent=61
exec "$GODOT" --path game "$@"
