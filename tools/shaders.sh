#!/bin/sh
# Fails when a battle makes shaders that should have been ready before it: with Low, where the project says another anti-aliasing than the player, and with High.
# It needs a graphics card or the software Vulkan driver of Mesa with xvfb (see look.sh), and about 7 GB of memory. The headless self-test makes no shaders and cannot see it.
#   tools/shaders.sh [LEVEL ...]    0 is Low, 2 is High
#   METHOD=mobile tools/shaders.sh   the same for everything drawn in one round: docs/speed.md
cd "$(dirname "$0")/.." || exit 1
if [ -z "$DISPLAY" ] && command -v xvfb-run >/dev/null; then screen='xvfb-run -a -s "-screen 0 320x180x24"'; else screen=; fi
# For one round the project says on an M chip that light is written down finely. Here a file of the player says it, in a folder of its own, and the test is the same.
if [ "$METHOD" = mobile ]; then
    home=$(mktemp -d); trap 'rm -rf "$home"' EXIT; export XDG_DATA_HOME="$home"
    name=$(sed -n 's/^config\/custom_user_dir_name.linuxbsd="\(.*\)"/\1/p' game/project.godot)
    mkdir -p "$home/$name"; printf '[rendering]\nviewport/hdr_2d=true\n' > "$home/$name/window.cfg"
fi
for level in ${*:-0 2}; do
    said=$(eval "$screen" timeout -k 5 "${LIMIT:-1500}" '"${GODOT:?set GODOT to the path of the Godot program}"' --rendering-method "${METHOD:-forward_plus}" --path game --audio-driver Dummy --resolution 320x180 --fixed-fps 8 -- \
        --firsts=kinds --only=halberd,riflemen,concord-power --drawn --shaders --preset="$level" --most="${MOST:-6}" 2>&1 | grep "^SHADERS" | cut -c1-600)
    echo "level $level: $said"
    case "$said" in *"SHADERS PASS"*) ;; *) echo "SHADERS NOT READY with level $level"; exit 1;; esac
done
echo "ALL SHADERS READY"
