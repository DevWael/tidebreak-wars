#!/bin/sh
# Opens the game and closes it again, many times, from the menu, from a match and while one is loading, and counts how often the program dies.
#   tools/goodbye.sh [ENDINGS] [AT_ONCE] [--hasty]      --hasty: without waiting for the work beside the drawing, as it was before
here=$(cd "$(dirname "$0")/.." && pwd)
all=${1:-30} at_once=${2:-3} how=$3
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
one() {
    n=$1; case $((n % 3)) in 0) what=menu ;; 1) what=match ;; *) what=loading ;; esac
    XDG_DATA_HOME="$work/$n" timeout -k 5 120 "${GODOT:?set GODOT to the path of the Godot program}" --headless --path "$here/game" --audio-driver Dummy -- "--goodbye=$what,$((n * 7 % 40 / 10)).$((n * 3 % 10))" $how > "$work/$n.txt" 2>&1
    code=$?; rm -rf "$work/$n"
    grep -q "^GOODBYE" "$work/$n.txt" || code="$code, and never came to the end"
    echo "$what $code $(sed -n 's/^GOODBYE //p' "$work/$n.txt") $(grep -c "still went on" "$work/$n.txt")" >> "$work/all"
    [ "$code" = 0 ] || { echo "$what, ending $n: $code"; grep -v "^$" "$work/$n.txt" | tail -${LINES_SHOWN:-3}; }
}
for lane in $(seq 1 "$at_once"); do (n=$lane; while [ "$n" -le "$all" ]; do one "$n"; n=$((n + at_once)); done) & done
wait
died=$(grep -vc "^[a-z]* 0 " "$work/all")
echo "$all endings, $died bad; $(grep -vc "with 0 under" "$work/all") with work under way, $(grep -c " 1$" "$work/all") waited in vain"
sed -n 's/^closed after \([0-9]*\) ms$/\1/p' "$work"/*.txt | sort -n | awk '{ t[NR] = $1 } END { if (NR) print "the wait: usual " t[int((NR + 1) / 2)] " ms, nine of ten " t[int(NR * 0.9 + 0.5)] " ms, worst " t[NR] " ms" }'
[ "$died" = 0 ]
