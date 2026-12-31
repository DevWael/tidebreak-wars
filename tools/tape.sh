#!/bin/sh
# The tape of a match between computers, for pictures: says where it lies, and plays the match first when it is not there yet (some minutes).
#   tools/tape.sh NAME [WORDS of SpeedTest -- film]     without words NAME is a match of tools/twelve.txt. TAPES=build/tapes
# A change of the rules makes other matches: then delete the tapes.
set -e
cd "$(dirname "$0")/.."
name=${1:?which match}; shift
file=${TAPES:-build/tapes}/$name.tape
if [ ! -s "$file" ]; then
    mkdir -p "$(dirname "$file")"
    [ $# -gt 0 ] || eval "set -- $(grep "^match $name " tools/twelve.txt | cut -d' ' -f3-)"
    dotnet build -c Release src/SpeedTest 2>&1 | grep -E ' error ' >&2 && exit 1
    dotnet src/SpeedTest/bin/Release/net10.0/TidebreakWars.SpeedTest.dll film "$@" "out=$file" moments > "$file.txt"
fi
echo "$PWD/$file"
