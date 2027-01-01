#!/bin/sh
# Prints the path of the Godot to start: a copy whose C# library has the repair that players get, or the given one when there is no such copy. docs/hunt.md, "Lost in the middle of a call".
#   program=$(tools/engine.sh GODOT_PROGRAM)       build and import the game first: the new copy is tried with it once
# The copy is made once, in ~/.cache/tidebreak, and anew when Godot or the repair changes. The given Godot is only read, never changed. All words go to the screen, not into the answer.
# On a Mac it asks before the first copy, because the copy loses its internet mark and is signed anew there. The answer is kept in ~/.cache/tidebreak/answer. Without a yes there is no copy.
# AS_IT_COMES=1 takes the given one without a question. ASK=1 asks once more. To begin afresh: delete ~/.cache/tidebreak.
given=${1:?which Godot: the path of the program}
here=$(cd "$(dirname "$0")/.." && pwd)
say() { echo "$*" >&2; }
as_it_is() { [ -z "$1" ] || say "$1 Godot is used as it is."; echo "$given"; exit 0; }
[ -z "$AS_IT_COMES" ] || as_it_is

# Where the program really is, behind links.
program=$given; links=0
while [ -L "$program" ] && [ $links -lt 20 ]; do
    to=$(readlink "$program"); links=$((links + 1))
    case $to in /*) program=$to ;; *) program=$(dirname "$program")/$to ;; esac
done
folder=$(cd "$(dirname "$program")" 2> /dev/null && pwd -P) || as_it_is
name=$(basename "$program")
case $folder in
    *.app/Contents/MacOS) from=${folder%/Contents/MacOS}; inside=Contents/MacOS/$name; api=$from/Contents/Resources/GodotSharp/Api ;;
    *) from=$folder; inside=$name; api=$from/GodotSharp/Api ;;
esac
[ -f "$api/Debug/GodotSharp.dll" ] || as_it_is "No C# library was found beside this Godot."
grep -q GivenBackFromItsPlace "$api/Debug/GodotSharp.dll" && as_it_is # it has the repair already

# Runs something for so many seconds at most: a Mac has no `timeout`.
within() {
    seconds=$1; shift
    "$@" < /dev/null & task=$!
    ( n=0; while [ $n -lt "$seconds" ]; do sleep 1; kill -0 $task 2> /dev/null || exit 0; n=$((n + 1)); done; kill -9 $task ) > /dev/null 2>&1 & watch=$!
    wait $task 2> /dev/null; code=$?
    kill $watch 2> /dev/null; wait $watch 2> /dev/null
    return $code
}
answers() { within "${PATIENCE:-20}" "$1" --version > /dev/null 2>&1; }
# The menu opens without a window and closes again. It writes nothing but a log.
opens() { within "${PATIENCE:-120}" "$1" --headless --path "$here/game" --audio-driver Dummy -- --goodbye=menu,0.1 > "$2" 2>&1 && grep -q "^GOODBYE" "$2"; }

cache=${TIDEBREAK_CACHE:-$HOME/.cache/tidebreak}
key=$(cat "$program" "$api/Debug/GodotSharp.dll" "$api/Release/GodotSharp.dll" "$here/src/Holder/Library.cs" "$here/src/Holder/Once.cs" "$here/src/Holder/Close.cs" "$here/tools/repaired_engine.sh" 2> /dev/null | cksum | tr ' ' '-')
place=$cache/godot-$key; copy=$place/$(basename "$from")
mac=; case $from in *.app) mac=1 ;; esac; [ "$(uname)" != Darwin ] || mac=1
if [ -n "$mac" ]; then
    answer=; [ -n "$ASK" ] || answer=$(cat "$cache/answer" 2> /dev/null)
    if [ "$answer" != yes ] && [ "$answer" != no ]; then
        # Nobody to ask: Godot as it is, and the question comes the next time.
        [ -t 0 ] && [ -t 2 ] || as_it_is
        say "Godot can close by itself, very rarely, through a fault in its C# library. A copy with a repair does not."
        say "The copy goes into $cache (220 MB), without the internet mark, and is signed on this computer. Your Godot stays as it is."
        printf 'Make it? [y/n] ' >&2
        read -r answer || say ""
        case $answer in [yY]|[yY][eE][sS]) answer=yes ;; [nN]|[nN][oO]) answer=no ;; *) as_it_is "No answer." ;; esac
        mkdir -p "$cache" 2> /dev/null && echo $answer 2> /dev/null > "$cache/answer"
        [ $answer = yes ] || say "Godot is used as it is."
        say "To be asked once more: ASK=1 tools/play.sh"
    fi
    [ "$answer" = yes ] || as_it_is
fi
if [ -f "$place/does-not-start" ]; then as_it_is "The repaired copy of Godot does not start on this computer (to try once more, delete $place)."; fi
if [ ! -x "$copy/$inside" ]; then
    say "A repaired copy of Godot is made, once. It takes a moment..."
    making=$cache/making-$$
    trap 'rm -rf "$making"' EXIT
    trap 'exit 1' HUP INT TERM
    mkdir -p "$making" 2> /dev/null || as_it_is "The repaired copy of Godot could not be made: nothing can be written in $cache."
    why=$("$here/tools/repaired_engine.sh" "$from" "$making/$(basename "$from")" 2>&1) || as_it_is "The repaired copy of Godot could not be made ($(echo "$why" | tail -1 | cut -c1-200))."
    if ! { answers "$making/$(basename "$from")/$inside" && opens "$making/$(basename "$from")/$inside" "$making/log.txt"; }; then
        # Perhaps it is the game that does not open. Then nothing is wrong with the copy, and it is tried again the next time.
        opens "$program" "$making/log-as-it-is.txt" || as_it_is "The game does not open without a window, so the repaired copy of Godot could not be tried."
        mkdir -p "$place" && tail -20 "$making/log.txt" > "$place/does-not-start" 2> /dev/null
        as_it_is "The repaired copy of Godot does not start on this computer."
    fi
    mkdir -p "$place"
    [ -e "$copy" ] || mv "$making/$(basename "$from")" "$copy" 2> /dev/null # or somebody else was faster
    [ -x "$copy/$inside" ] || as_it_is "The repaired copy of Godot could not be put into $place."
    say "It is made: $copy"
    # Copies that nobody has used for a month.
    find "$cache" -maxdepth 1 -name 'godot-*' -mtime +30 ! -path "$place" -exec rm -rf {} + 2> /dev/null
fi
answers "$copy/$inside" || as_it_is "The repaired copy of Godot does not answer (to have it made anew, delete $place)."
touch "$place" 2> /dev/null
echo "$copy/$inside"
