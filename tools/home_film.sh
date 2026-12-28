#!/bin/bash
# Makes the film behind the first screen anew, for example when the models have changed: game/assets/film/home.ogv and home.webp.
#   tools/home_film.sh FOLDER [PART...]     1 2 3 4 5 6 join; without a part, all of them
#   PREVIEW=1 tools/home_film.sh FOLDER     only four pictures of each part, on one sheet: FOLDER/preview.webp. Look at it first
# FOLDER gets the raw pictures and the tapes. It takes three hours without a graphics card, the preview 15 minutes. It needs GODOT, dotnet,
# xvfb and ffmpeg with libtheora. When rules or computers change, the same seed is another match: then look for new moments with
#   dotnet run -c Release --project src/SpeedTest -- film 1v1 Admiral from=5012 map="Storm Coast" minutes=26 hour=Dusk sights
# which lists villages, giants that walk, ships that fire together and soldiers on ropes, with the tick and the place in m.
# The film in the game was drawn with the rules of commit 3cbe24e1: from there this one command draws the same film again.
set -e
[ $# -ge 1 ] || { sed -n '2,10s/^# *//p' "$0"; exit 2; }
cd "$(dirname "$0")/.."
mkdir -p "$1"; folder=$(realpath "$1"); shift
seconds=8 fade=1 rate=24 parts="1 2 3 4 5 6"
part() { # NUMBER KIND,TICK,X,Z SPEED ASIDE and the match, as the speed test needs it. Opening shows the place, Hero who is there
    number=$1 scene=$2 speed=$3 aside=$4; shift 4
    name=$(printf '%s' "$*" | md5sum | cut -c1-8)
    [ -f "$folder/$name.tidereplay" ] || dotnet run -c Release --project src/SpeedTest -- film "$@" out="$folder/$name.tidereplay"
    rm -rf "${folder:?}/$number"
    FILM_SIZE=${FILM_SIZE:-1280x720} FILM_RATE=$rate tools/film.sh "$folder/$name.tidereplay" "$folder/$number" "--scenes=$scene" "--shot=1,0,$seconds,$speed,$aside" --quality=High ${PREVIEW:+--every=${EVERY:-60}}
}
for one in ${*:-$parts join}; do case $one in
1) part 1 Opening,5120,1388,475 1 0.35   2v2 Hard from=2006 map="Great Delta" minutes=25 hour=Dusk countries=egypt,usa,russia,china ;;    # a fortress in the river
2) part 2 Opening,5120,478,1114 1 0.2    1v1 Admiral from=2004 map="Coral Isles" minutes=35 hour=Dusk countries=germany,iran ;;           # a village before the first shot
3) part 3 Hero,15440,1440,1180 0.85 0.3   1v1 Admiral from=5009 map="Storm Coast" minutes=26 hour=Dusk countries=germany,usa ;;              # a giant wades through the sea between two ships
4) part 4 Opening,30425,1140,1700 0.9 0.2 1v1 Hard from=5012 map="Storm Coast" minutes=26 hour=Dusk countries=usa,russia ;;                  # soldiers slide down ropes
5) part 5 Hero,18300,1340,1620 0.85 0.3   1v1 Hard from=5012 map="Storm Coast" minutes=26 hour=Dusk countries=usa,russia ;;                  # the giant of the other side steps into the sea
6) part 6 Opening,7300,950,750 0.9 0.2    1v1 Admiral from=5013 map="Coral Isles" minutes=26 hour=Dusk countries=germany,usa ;;              # a fleet fires before a fortress
join)
    if [ -n "$PREVIEW" ]; then
        set --; for n in $parts; do set -- "$@" $(ls "$folder/$n"/*.jpg | head -4); done
        list=$(mktemp -d); n=0; for picture; do ln -s "$picture" "$list/$(printf %03d $n).jpg"; n=$((n + 1)); done
        ffmpeg -v error -y -i "$list/%03d.jpg" -vf "scale=640:-2,tile=4x$(wc -w <<< "$parts"):padding=6" -frames:v 1 "$folder/preview.webp"; rm -r "$list"; continue
    fi
    # Each part melts into the next, and the last one into the first, so that nobody sees where it begins again.
    # The fleet comes from the left, where the menu stands: its part is shown the other way round.
    step=$((seconds - fade)) inputs=() chain="[5]hflip[m5];" last="[0]" count=$(wc -w <<< "$parts")
    for n in $parts 1; do inputs+=(-framerate $rate -pattern_type glob -i "$folder/$n/*.jpg"); done
    for n in $(seq "$count"); do from="[$n]"; [ "$n" = 5 ] && from="[m5]"; chain+="$last${from}xfade=duration=$fade:offset=$((n * step))[v$n];"; last="[v$n]"; done
    # From the middle of the first part to the same picture of its second showing.
    ffmpeg -v error -y "${inputs[@]}" -filter_complex "${chain}${last}trim=start=$fade:duration=$((count * step)),setpts=PTS-STARTPTS,format=yuv420p[out]" -map "[out]" -r $rate -c:v libtheora -b:v 2600k -g 48 "$folder/home.ogv"
    ffmpeg -v error -y -i "$folder/home.ogv" -frames:v 1 -quality 92 "$folder/home.webp"
    cp "$folder/home.ogv" "$folder/home.webp" game/assets/film/
    ls -l game/assets/film ;;
esac; done
