#!/bin/bash
# Pictures of the film of a replay: tools/film.sh REPLAY FOLDER [options of game/FilmStrip.cs, for example --each=2 --only=3,4]
# --plan instead of pictures says only what the film would be. The pictures are put on one sheet, FOLDER/sheet.webp.
set -e
cd "$(dirname "$0")/.."
replay=$(realpath "$1"); mkdir -p "$2"; folder=$(realpath "$2"); shift 2
size=${FILM_SIZE:-1280x720}
run=(); [ "$(uname)" = Linux ] && [ -z "$DISPLAY" ] && run=(xvfb-run -a -s "-screen 0 ${size}x24")
"${run[@]}" "${GODOT:-godot}" --path game --resolution "$size" --windowed --audio-driver Dummy --fixed-fps ${FILM_RATE:-20} -- "--match-film=$replay" "--strip=$folder" "$@" 2>&1 | sed -u '/^ERROR: BUG: Unref/,$d' | grep --line-buffered -v -e '^Godot Engine' -e '^Vulkan' -e '^$'
command -v ffmpeg >/dev/null || exit 0
ls "$folder"/[0-9]*.webp >/dev/null 2>&1 || exit 0
rm -f "$folder/sheet.webp"
ffmpeg -v error -y -pattern_type glob -i "$folder/[0-9]*.webp" -vf "crop=iw:iw/2.39,scale=640:-2,tile=3x$(( ($(ls "$folder"/[0-9]*.webp | wc -l) + 2) / 3 )):padding=6" -frames:v 1 "$folder/sheet.webp"
