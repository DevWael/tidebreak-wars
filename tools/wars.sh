#!/bin/sh
# Wars for the coast of several persons without a window, with all that can go wrong, three beside each other: docs/war-together.md
#   tools/wars.sh [WARS OF EACH KIND]        build first: dotnet build -c Release src/TogetherTest
cd "$(dirname "$0")/.." || exit 2
test=src/TogetherTest/bin/Release/net10.0/TidebreakWars.TogetherTest wars=${1:-1}
work=$(mktemp -d)
trap 'cat "$work"/* 2> /dev/null; rm -rf "$work"' EXIT
one() { n=$1 people=$2 story=$3 weather=$4; "$test" war "--people=$people" "--wars=$wars" "--seed=$((n * 100))" "--ticks=${TICKS:-500}" --rounds=5 "--weather=$weather" "--story=$story" > "$work/$n" 2>&1; }
one 1 3 "1:leave=1;3:back=1" 40,30,30,20 & one 2 3 "2:leave=0;4:back=0" 40,30,30,20 & one 3 3 "2:crash=0;3:back=0" 40,30,30,20 & wait
one 4 2 "1:returns=1;3:apart=1" 40,30,30,20 & one 5 2 "2:table=1;4:back=1" 40,30,30,20 & one 6 4 "1:crash=2;2:leave=1;4:back=2;5:back=1" 40,30,30,20 & wait
one 7 4 "" 80,60,50,30 & one 8 2 "" 0,0,0,0 & one 9 3 "2:leave=2;2:leave=1" 40,30,30,20 & wait
[ "$(cat "$work"/* | grep -c "^WAR PASS")" -eq 9 ] && echo "WARS ALL PASS" || { echo "WARS FAIL"; exit 1; }
