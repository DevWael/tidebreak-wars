#!/bin/sh
# Runs the self-test of the game: it plays with mouse and keys and checks that the game reacts. Its parts run side by side,
# each with its own settings, which takes about 40 seconds instead of 80.
# PARTS="units guide" runs only these. METHOD=mobile draws everything in one round, as docs/speed.md tells: slow without a graphics card, so one part at a time and with a longer LIMIT.
#   tools/selftest.sh [WIDTHxHEIGHT] [--shots=FOLDER]
# It needs xvfb, and GODOT with the path of the program. Build the game first.
size=${1:-960x540}
[ $# -gt 0 ] && shift
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
for part in ${PARTS:-orders controls pad padmenus news menus,settings bases rebuild fast gameplay record saves loading replays film photo armoury scenes story size forts places houses transports teams allies plans planstogether players wishes coast own own-match together friends duo race signs survival shared missions firsthour eleven twelve sharp conquest alliance evening ends rivals harbour isle isle2 daily breaking lightfire rising weight nature land firepower units arsenal upgrades warriors ships vehicle gold alarms newplayer boons giants mines vehicles flyers guide kit languages languages2 languages3 languages4 commanders narrator powers patrol life walls powerbar spies weather wild sea under wrecks night weapons-nato weapons-soviet hands cleanup hurry kinds mixed starts ways wander homeways last-battle alive companions}; do
    mkdir -p "$work/$part"
    { XDG_DATA_HOME="$work/$part" xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-240}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" \
        --fixed-fps 20 --audio-driver Dummy --rendering-method "${METHOD:-gl_compatibility}" --windowed --resolution "$size" -- --selftest "--only=$part" "$@" > "$work/$part.txt" 2>&1; echo $? > "$work/$part.code"; } &
done
[ -n "$PARTS" ] || timeout -k 5 "${LIMIT:-240}" "$GODOT" --headless --path "$(dirname "$0")/../game" -- --budget > "$work/budget.txt" 2>&1 & # what the graphics card may be asked for: docs/speed.md
wait
failed=0
<<<<<<< HEAD
for part in ${PARTS:-orders controls pad padmenus news menus,settings bases rebuild fast gameplay record saves loading replays film photo armoury scenes story size forts places houses transports teams allies plans planstogether players wishes coast own own-match together friends duo race signs survival shared missions firsthour eleven twelve sharp conquest alliance evening ends rivals harbour isle isle2 daily breaking lightfire rising weight nature land firepower units arsenal upgrades warriors ships vehicle gold alarms newplayer boons giants mines vehicles flyers guide kit languages languages2 languages3 languages4 commanders narrator powers patrol life walls powerbar spies weather wild sea under wrecks night weapons-nato weapons-soviet hands cleanup hurry kinds mixed starts ways wander homeways last-battle alive}; do
||||||| 2beb00b93
for part in ${PARTS:-orders controls pad padmenus news menus,settings bases rebuild fast gameplay record saves loading replays film photo armoury scenes story size forts places houses transports teams allies plans planstogether players wishes coast own own-match together friends duo race signs survival shared missions firsthour eleven twelve sharp conquest alliance evening ends rivals harbour isle isle2 daily breaking rising weight nature land firepower units arsenal upgrades warriors ships vehicle gold alarms newplayer boons giants mines vehicles flyers guide kit languages languages2 languages3 languages4 commanders narrator powers patrol life walls powerbar spies weather wild sea under wrecks night weapons-nato weapons-soviet hands cleanup hurry kinds mixed starts ways wander homeways last-battle alive}; do
=======
for part in ${PARTS:-orders controls pad padmenus news menus,settings bases rebuild fast gameplay record saves loading replays film photo armoury scenes story size forts places houses transports teams allies plans planstogether players wishes coast own own-match together friends duo race signs survival shared missions firsthour eleven twelve sharp conquest alliance evening ends rivals harbour isle isle2 daily breaking rising weight nature land firepower units arsenal upgrades warriors companions ships vehicle gold alarms newplayer boons giants mines vehicles flyers guide kit languages languages2 languages3 languages4 commanders narrator powers patrol life walls powerbar spies weather wild sea under wrecks night weapons-nato weapons-soviet hands cleanup hurry kinds mixed starts ways wander homeways last-battle alive}; do
>>>>>>> 7f9987c76
    grep -E "^(ok|FAIL|ERROR|     |   at )" "$work/$part.txt"
    grep -q "^SELFTEST PASS" "$work/$part.txt" || { failed=1; echo "FAIL part $part"; grep -q "^SELFTEST" "$work/$part.txt" || tail -15 "$work/$part.txt"; }
    # A player sees it too when the game dies while it closes: 128 and more is a signal.
    [ "$(cat "$work/$part.code")" -lt 128 ] || { failed=1; echo "FAIL part $part: the program died with signal $(($(cat "$work/$part.code") - 128)), also if all is well above"; tail -15 "$work/$part.txt"; }
done
if [ -z "$PARTS" ]; then grep -E "^(FAIL|BUDGET)" "$work/budget.txt"; grep -q "^BUDGET PASS" "$work/budget.txt" || { failed=1; tail -15 "$work/budget.txt"; }; fi
[ $failed = 0 ] && echo "SELFTEST PASS" || echo "SELFTEST FAIL"
exit $failed
