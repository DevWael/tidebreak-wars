#!/bin/sh
# Fails when a battle makes shaders that should have been ready before it: with Low, where the project says another anti-aliasing than the player, and with High.
# It needs a graphics card or the software Vulkan driver of Mesa with xvfb (see look.sh), and about 7 GB of memory. The headless self-test makes no shaders and cannot see it.
#   tools/shaders.sh [LEVEL ...]    0 is Low, 2 is High
#   METHOD=mobile tools/shaders.sh   the same for everything drawn in one round: docs/speed.md
cd "$(dirname "$0")/.." || exit 1
if [ -z "$DISPLAY" ] && command -v xvfb-run >/dev/null; then screen='xvfb-run -a -s "-screen 0 320x180x24"'; else screen=; fi
for level in ${*:-0 2}; do
    said=$(eval "$screen" timeout -k 5 "${LIMIT:-1500}" '"${GODOT:?set GODOT to the path of the Godot program}"' --rendering-method "${METHOD:-forward_plus}" --path game --audio-driver Dummy --resolution 320x180 --fixed-fps 8 -- \
        --firsts=kinds --only=halberd,riflemen,concord-power --drawn --shaders --preset="$level" --most="${MOST:-6}" 2>&1 | grep "^SHADERS" | cut -c1-600)
    echo "level $level: $said"
    case "$said" in *"SHADERS PASS"*) ;; *) echo "SHADERS NOT READY with level $level"; exit 1;; esac
done
echo "ALL SHADERS READY"
