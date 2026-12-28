#!/bin/bash
# Makes the film behind the first screen anew, for example when the models have changed: game/assets/film/home.ogv and home.webp.
#   tools/home_film.sh FOLDER [PART...]     1 2 3 4 join; without a part, all of them
# FOLDER gets the raw pictures. It takes one to two hours without a graphics card. It needs GODOT, dotnet, xvfb and ffmpeg with libtheora.
# Look at the parts first with tools/film.sh: when rules or the director change, the numbers of the shots can mean something else.
set -e
[ $# -ge 1 ] || { sed -n '2,5s/^# *//p' "$0"; exit 2; }
cd "$(dirname "$0")/.."
mkdir -p "$1"; folder=$(realpath "$1"); shift
seconds=8 fade=1 rate=24
tape() { # NAME and what the speed test needs to play it
    name=$1; shift
    [ -f "$folder/$name.tidereplay" ] || dotnet run -c Release --project src/SpeedTest -- film "$@" out="$folder/$name.tidereplay"
}
part() { # NUMBER TAPE STAGE,SHOT SPEED ASIDE
    rm -rf "$folder/$1"
    FILM_SIZE=1280x720 FILM_RATE=$rate tools/film.sh "$folder/$2.tidereplay" "$folder/$1" "--shot=$3,$seconds,$4,$5" --quality=Ultra
}
for one in ${*:-1 2 3 4 join}; do case $one in
1) tape mission 1v1 Medium mission=nine1 from=3 minutes=40; part 1 mission 4,0 0.7 0.25 ;;                                                       # tanks at the edge of the sea before the Mount
2) tape winter 2v2 Hard from=9 minutes=40 harbour weather=Often powers map="White Sea"; part 2 winter 0,0 1 0.25 ;;                              # a base in the snow
3) tape night 1v1 Hard first=Admiral from=9 minutes=45 hour=Night powers countries=usa,china map="Storm Coast"; part 3 night 0,0 1 0.25 ;;      # lights in the dark
4) tape winter 2v2 Hard from=9 minutes=40 harbour weather=Often powers map="White Sea"; part 4 winter 0,1 0.7 0.25 ;;                            # over the ice
join) # Each part melts into the next, and the last one into the first, so that nobody sees where it begins again.
    step=$((seconds - fade))
    inputs=() chain="" last="[0]"
    for n in 1 2 3 4 1; do inputs+=(-framerate $rate -pattern_type glob -i "$folder/$n/*.jpg"); done
    for n in 1 2 3 4; do chain+="$last[$n]xfade=duration=$fade:offset=$((n * step))[v$n];"; last="[v$n]"; done
    # From the middle of the first part to the same picture of its second showing.
    ffmpeg -v error -y "${inputs[@]}" -filter_complex "${chain}${last}trim=start=$fade:duration=$((4 * step)),setpts=PTS-STARTPTS,format=yuv420p[out]" -map "[out]" -r $rate -c:v libtheora -b:v 3400k -g 48 "$folder/home.ogv"
    ffmpeg -v error -y -i "$folder/home.ogv" -frames:v 1 -quality 92 "$folder/home.webp"
    cp "$folder/home.ogv" "$folder/home.webp" game/assets/film/
    ls -l game/assets/film ;;
esac; done
