#!/bin/sh
# Gives the finished sounds the same loudness and copies them into the game. Short effects stay .wav; loops, speech and
# music become .ogg to save space. Running it twice gives the same files.
# Usage: tools/sounds/install.sh [folder with finished sounds]
set -eu
from=${1:-$HOME/sound-sources/out}
to=$(dirname "$0")/../../game/sounds
python=${PYTHON:-$HOME/.local/opt/audio/venv/bin/python}
mkdir -p "$to"
level=$(mktemp -d)
trap 'rm -rf "$level"' EXIT
for file in "$from"/*.wav "$from"/*.ogg; do [ ! -e "$file" ] || cp "$file" "$level"/; done
"$python" "$(dirname "$0")/level.py" --write "$level"
for file in "$level"/*; do
  name=$(basename "$file"); name=${name%.*}
  case $name in
    music_*|surf|wind|rush|gulls|tanks|hovers|ships|nuke|wave|gates*|sunbeam|sandstorm|rain|bomber|thunder*|alarm|launch*|start_*|v_*|a_*) kind=ogg; other=wav ;;
    *) kind=wav; other=ogg ;;
  esac
  rm -f "$to/$name.$other" "$to/$name.$other.import"
  case $file in
    *.$kind) cp "$file" "$to/$name.$kind" ;;
    *) ffmpeg -v error -y -i "$file" -c:a libvorbis -q:a 7 -fflags +bitexact -flags:a +bitexact "$to/$name.ogg" ;;
  esac
done
ls "$to"/*.wav "$to"/*.ogg | wc -l
echo "Now run: godot --headless --path game --import"
