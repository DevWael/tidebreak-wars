#!/bin/sh
# Development only: saves pictures of a match with the same renderer as a Mac, on a computer without a graphics card.
#   tools/look.sh FOLDER "TICK,X,Z,ZOOM,NAME[,TURN];..."  [WIDTHxHEIGHT] [more options]
#   tools/look.sh FOLDER match  [WIDTHxHEIGHT] [more options]    the menu, seven moments and the result, with the panels
# Options: --map="White Sea" (or --map=practice-eight, the plain map of 2 km), --sea=Slow|VerySlow|LowWater|HighWater, --bases, --fog, --hud (with the panels and plates), --quality=High|Medium|Low, --scale=0.5 (a smaller 3D picture, faster), --times (how long each frame took).
# In front of the command: METHOD=gl_compatibility for the renderer of old computers, SMOOTH=1 for smooth edges
# (much slower), LIMIT=SECONDS to give up earlier or later.
# It needs xvfb and the software Vulkan driver of Mesa (package mesa-vulkan-drivers; VK_ICD_FILENAMES if it is unpacked
# by hand), and GODOT with the path of the program. A picture takes about half a minute.
[ $# -ge 2 ] || { sed -n '2,9s/^# *//p' "$0"; exit 2; }
folder=$1 views=$2 size=${3:-960x540}
[ $# -gt 3 ] && shift 3 || shift $#
[ -n "$SMOOTH" ] || set -- --rough "$@"
if [ "$views" = match ]; then set -- "--pictures=$folder" "$@"; else set -- "--views=$folder" "--at=$views" "$@"; fi
mkdir -p "$folder"
exec xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-300}" "${GODOT:?set GODOT to the path of the Godot program}" --path "$(dirname "$0")/../game" --audio-driver Dummy --fixed-fps 15 \
    --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- "$@"
