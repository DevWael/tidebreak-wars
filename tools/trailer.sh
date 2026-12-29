#!/bin/bash
# Makes the trailer: docs/trailer.md. The shots are in tools/trailer/shots.txt, the cuts in tools/trailer/long.txt and short.txt.
#   tools/trailer.sh FOLDER [STEP...]     tapes draw ears cut; without a step, all of them
#   ONLY=fall,ghost tools/trailer.sh FOLDER draw       only these shots. A picture that is there already is not drawn again: delete the folder of a shot first
#   SIZE=800x334 EVERY=2 tools/trailer.sh FOLDER       small and rough, for the cut: half an hour. The full size takes four hours without a graphics card
# It needs GODOT, dotnet, xvfb, ffmpeg, and python with numpy and pillow. A large map needs 6 GB of memory, so the matches come one after the other.
# When rules or computers change, the same seed is another match, and other moments have to be found: "trailer" of src/SpeedTest lists them.
# The film was drawn with the rules of the commit that is named in docs/trailer.md.
set -e
[ $# -ge 1 ] || { sed -n '2,9s/^# *//p' "$0"; exit 2; }
cd "$(dirname "$0")/.."
mkdir -p "$1"; folder=$(realpath "$1"); shift
size=${SIZE:-1920x804} plan=$PWD/tools/trailer/shots.txt
export MALLOC_ARENA_MAX=2 DOTNET_GCConserveMemory=8 DOTNET_gcConcurrent=0
tapes="wadden1 delta1 estuary1 ember1 storm1 fjord1 coral1"
tape() { name=$1; shift; [ -s "$folder/$name.tidereplay" ] || dotnet run -c Release --project src/SpeedTest -- trailer "$@" out="$folder/$name.tidereplay" > "$folder/$name.txt"; }
quiet() { grep --line-buffered -E 'ready|done|xception|There is' || true; }
for step in ${*:-tapes draw ears cut}; do case $step in
tapes) # each also writes what is worth a picture in it: FOLDER/NAME.txt
    tape wadden1 1v1 Admiral from=31 map="Wadden Sea" minutes=26 countries=usa,russia
    tape delta1 4v4 Admiral from=25 map="Great Delta" minutes=26 countries=egypt,usa,germany,france,russia,china,iran,pakistan
    tape estuary1 3v3 Admiral from=26 map="Amber Estuary" minutes=26 countries=france,usa,germany,russia,china,iran
    tape ember1 2v2 Admiral from=22 map="Ember Island" minutes=26 countries=usa,germany,russia,china
    tape storm1 4v4 Admiral from=21 map="Storm Coast" minutes=28 countries=usa,germany,france,egypt,russia,china,iran,north-korea
    tape fjord1 2v2 Admiral from=24 map="Northern Fjords" minutes=26 countries=germany,usa,russia,north-korea
    tape coral1 3v3 Admiral from=23 map="Coral Isles" minutes=26 countries=usa,egypt,germany,russia,china,iran ;;
draw)
    for name in ${TAPES:-$tapes}; do
        xvfb-run -a -s "-screen 0 ${size}x24" "${GODOT:?}" --path game --resolution "$size" --windowed --audio-driver Dummy --fixed-fps 24 --rendering-method forward_plus -- \
            "--trailer=$folder/pictures" "--tape=$folder/$name.tidereplay" "--plan=$plan" "--every=${EVERY:-1}" ${ONLY:+--only=$ONLY} 2>&1 | quiet
    done ;;
ears) # the same shots without pictures: the engine writes down what is heard in them
    mkdir -p "$folder/sounds"
    for name in ${TAPES:-$tapes}; do
        xvfb-run -a -s "-screen 0 320x134x24" "${GODOT:?}" --path game --resolution 320x134 --windowed --write-movie "$folder/sounds/$name.avi" --fixed-fps 24 --rendering-method forward_plus -- \
            "--trailer=$folder/sounds" "--tape=$folder/$name.tidereplay" "--plan=$plan" --ears ${ONLY:+--only=$ONLY} > "$folder/sounds/$name.log" 2>&1 || true
        ffmpeg -v error -y -i "$folder/sounds/$name.avi" -vn "$folder/sounds/$name-all.wav"; rm "$folder/sounds/$name.avi"
        grep '^ears' "$folder/sounds/$name.log" | while read -r _ shot from many; do
            ffmpeg -v error -y -ss "$(bc -l <<< "$from / 24")" -t "$(bc -l <<< "$many / 24 + 1.5")" -i "$folder/sounds/$name-all.wav" "$folder/sounds/$shot.wav" < /dev/null
        done
    done ;;
cut)
    for cut in long short; do python3 tools/trailer/cut.py tools/trailer/$cut.txt "$folder/pictures" "$folder/sounds" "$folder/tidebreak-wars-$cut.mp4" --size "${size%x*}" --sheet "$folder/$cut.jpg"; done ;;
*) echo "There is no step $step"; exit 2 ;;
esac; done
