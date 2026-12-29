#!/bin/sh
# A Mac with a very large screen, made up on Linux: the first start of the game must write down that it draws fewer points and begin
# again by itself, the second must be the game with the same arguments, and there must be no third. docs/speed.md, "A very large window of a Mac".
# It needs xvfb, and GODOT with the path of the program. Build the game first.
work=$(mktemp -d)
here=$(cd "$(dirname "$0")/.." && pwd)
cat > "$work/run.sh" <<X
cd "$here"
"\$GODOT" --path game --audio-driver Dummy --rendering-method gl_compatibility --windowed --resolution 640x360 --verbose
sleep 25 # long enough for a third one
grep -l "$work" /proc/[0-9]*/environ 2>/dev/null | cut -d/ -f3 | while read p; do grep -qa odot /proc/\$p/comm && { tr '\0' ' ' < /proc/\$p/cmdline >> "$work/second.txt"; echo >> "$work/second.txt"; kill \$p; }; done
X
TIDEBREAK_SCREEN=6720x3780 XDG_DATA_HOME="$work/data" timeout 120 xvfb-run -a -s "-screen 0 640x360x24" sh "$work/run.sh" > "$work/log.txt" 2>&1
begins=$(grep -c "^BEGINS AGAIN" "$work/log.txt")
grep "^BEGINS AGAIN" "$work/log.txt"
echo "Running after that: $(cat "$work/second.txt" 2>/dev/null)"
find "$work/data" -name window.cfg -exec cat {} \;
if [ "$begins" = 1 ] && [ "$(wc -l < "$work/second.txt")" = 1 ] && grep -q -- "--path $here/game/" "$work/second.txt" && grep -q "GAME WITH FEWER POINTS" "$work/log.txt"; then echo "BEGIN AGAIN PASS"; rm -rf "$work"; else echo "BEGIN AGAIN FAIL, see $work"; exit 1; fi
