#!/bin/sh
# Makes the files of maps about 40 % smaller without losing anything: run it after a script of tools/maps or tools/coast has written some.
#   tools/maps/tight.sh                     all of game/maps/*.view and data/maps/*.land. What is packed already stays
#   tools/maps/tight.sh same FOLDER         whether they all say the same as the files with these names in FOLDER, in the old form or the new
#   tools/maps/tight.sh time                how long it takes to read them all
#   tools/maps/tight.sh plain FILE FOLDER   writes a file in the form of tools/maps/pack.py into FOLDER, for a script that wants to read it
# It needs the .NET SDK. How it works: docs/download-parts.md
cd "$(dirname "$0")/../.." || exit 1
wrong=$(dotnet build -c Release -v q src/MapPress 2>&1 | grep -E " error |rror :" | sort -u)
[ -z "$wrong" ] || { echo "$wrong"; exit 1; }
press() { dotnet src/MapPress/bin/Release/net10.0/TidebreakWars.MapPress.dll "$@"; }
case ${1:-pack} in
    pack) press pack game/maps/*.view data/maps/*.land ;;
    same) press same "$2" game/maps/*.view data/maps/*.land ;;
    time) press time game/maps/*.view && press time data/maps/*.land ;;
    *) press "$@" ;;
esac
