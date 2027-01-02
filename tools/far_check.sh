#!/bin/sh
# Before the first evening with a friend far away: does this network find him? It takes less than a minute.
#   tools/far_check.sh
# It writes a code of its own into the public phone book, looks it up again from a second socket, names the kind of the router
# and says in one line whether it works. The details are in together.txt beside this folder of the game; nothing in it names an address in full.
cd "$(dirname "$0")/.." || exit 1
command -v dotnet > /dev/null || { echo "The program dotnet is not here. It is the one that builds the game: docs/developers.md"; exit 1; }
wrong=$(dotnet build src/TogetherTest -c Release -v q 2>&1 | grep " error ")
[ -z "$wrong" ] || { echo "$wrong"; exit 1; }
exec dotnet src/TogetherTest/bin/Release/net10.0/TidebreakWars.TogetherTest.dll check "$@"
