#!/bin/sh
# Everything that has to pass before a branch goes into main: the build, the documents, the rules, the self-test in groups
# that four processors can carry, the sound of a large battle, and the graphics budget. About 15 minutes. Do not build or take pictures meanwhile.
#   tools/test_all.sh [FOLDER]      FOLDER keeps the full reports and the pictures of the self-test
here=$(cd "$(dirname "$0")/.." && pwd)
out=${1:-$(mktemp -d)}
mkdir -p "$out"
failed=0
say() { if [ "$1" = 0 ]; then echo "PASS $2"; else echo "FAIL $2"; failed=1; fi; }
dotnet build "$here/game/TidebreakWars.csproj" > "$out/build.txt" 2>&1; say $? build
[ $failed = 0 ] || { grep " error " "$out/build.txt" | sort -u | head; exit 1; }
timeout 900 "${GODOT:?set GODOT to the path of the Godot program}" --headless --path "$here/game" --import > "$out/import.txt" 2>&1; say $? import
python3 "$here/tools/check.py" > "$out/check.txt" 2>&1; say $? documents
"$here/tools/rules_test.sh" > "$out/rules.txt" 2>&1; grep -q "^Passed!" "$out/rules.txt"; say $? rules; grep "^Passed!\|^Failed" "$out/rules.txt" | head -20
n=0
known=
for group in "orders fast gameplay menus,settings" "bases rebuild news units arsenal" "vehicle gold allies upgrades" "saves replays missions" "guide powers record size flyers" "forts places wishes vehicles" "weapons-nato weapons-soviet" "teams players commanders" "patrol weather" "narrator survival warriors ships" "languages languages2" "languages3 mines" "houses walls transports boons" "harbour daily night giants breaking firepower" "pad padmenus film" ${MORE:+"$MORE"}; do
    n=$((n + 1)); known="$known $group"
    mkdir -p "$out/shots-$n"
    PARTS="$group" LIMIT="${LIMIT:-900}" "$here/tools/selftest.sh" 1600x900 "--shots=$out/shots-$n" > "$out/selftest-$n.txt" 2>&1; say $? "self-test: $group"
    grep "^FAIL" "$out/selftest-$n.txt"
done
# A part that selftest.sh knows and no group above has would never run here.
for part in $(sed -n 's/^for part in ${PARTS:-\(.*\)}; do$/\1/p' "$here/tools/selftest.sh" | head -1); do
    case " $known " in *" $part "*) ;; *) echo "FAIL part $part of the self-test is in no group of tools/test_all.sh"; failed=1 ;; esac
done
timeout 200 "$GODOT" --headless --path "$here/game" -- --soundtest > "$out/sound.txt" 2>&1; grep -q "^SOUNDTEST PASS" "$out/sound.txt"; say $? "sound of a large battle"; grep "^FAIL" "$out/sound.txt"
timeout 300 "$GODOT" --headless --path "$here/game" -- --budget > "$out/budget.txt" 2>&1; grep -q "^BUDGET PASS" "$out/budget.txt"; say $? budget; grep "^FAIL" "$out/budget.txt"
[ $failed = 0 ] && echo "ALL PASS" || echo "NOT READY: reports in $out"
exit $failed
