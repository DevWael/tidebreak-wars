#!/bin/sh
# Development only: saves pictures of a match with the same renderer as a Mac, on a computer without a graphics card.
#   tools/look.sh FOLDER "TICK,X,Z,ZOOM,NAME;..."  [WIDTHxHEIGHT] [more options]
# It needs xvfb and the software Vulkan driver of Mesa (package mesa-vulkan-drivers; VK_ICD_FILENAMES if it is unpacked
# by hand), and GODOT with the path of the program. A picture takes about half a minute.
folder=$1 views=$2 size=${3:-960x540}
[ $# -gt 3 ] && shift 3 || shift $#
mkdir -p "$folder"
exec xvfb-run -a -s "-screen 0 ${size}x24" timeout -k 5 "${LIMIT:-300}" "$GODOT" --path "$(dirname "$0")/../game" --audio-driver Dummy --fixed-fps 15 \
    --rendering-method "${METHOD:-forward_plus}" --windowed --resolution "$size" -- --rough "--views=$folder" "--at=$views" "$@"
