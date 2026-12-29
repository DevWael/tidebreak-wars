#!/bin/bash
# Makes the film behind the first screen anew, for example when the models have changed: game/assets/film/home.webp, 3840 x 2160, and home.ogv, 3200 x 1800.
#   tools/home_film.sh FOLDER PART...      draws these parts: 1 2 3 4 5 6. It can be stopped at any time; the same command goes on where it was
#   tools/home_film.sh FOLDER join         puts the parts together. PARTS_FROM=origin takes those that other computers have pushed
#   LOOK=1 tools/home_film.sh FOLDER PART  only one picture out of the middle of the part. Look at it in full size before anything long begins
#   TEST=1 tools/home_film.sh FOLDER PART  the whole part in small, 480 x 270, and looks for things that vanish or flash: see tools/film_check.py. Some minutes
#   PUSH=1 tools/home_film.sh FOLDER PART  pushes every pack of 48 pictures as soon as it is drawn, to the branch home-film-part-N, which has nothing else
#   PICTURES=0-95 before it draws only these of the 192 pictures: so two computers share a part
# A picture takes about 50 seconds without a graphics card, so a part takes three hours, and 8 GB of memory: only one program on a computer.
# FOLDER gets the copy of the game (3 GB), the tapes, the pictures (10 MB each) and the packs. It needs GODOT, dotnet, ffmpeg with libx264 and libtheora,
# python3 with numpy, pillow, scipy and numba, and on Linux xvfb. On a Mac the screen must have at least 3840 x 2160 points.
# When rules or computers change, the same seed is another match: then look for new moments with
#   dotnet run -c Release --project src/SpeedTest -- film 1v1 Admiral from=5012 map="Storm Coast" minutes=26 hour=Dusk sights
# which lists villages, giants that walk, ships that fire together and soldiers on ropes, with the tick and the place in m.
set -eo pipefail
[ $# -ge 2 ] || { sed -n '2,16s/^# *//p' "$0"; exit 2; }
cd "$(dirname "$0")/.."
mkdir -p "$1"; folder=$(cd "$1" && pwd); shift
seconds=8 fade=1 rate=24 pack=48 all="2 1 5 4 6 3" # in this order, and the still picture is out of the middle of the first
count=$((seconds * rate))
painted="delta- fort- storm- desert- rampart tower gatehouse keep"

prepare() {
    state=$(git rev-parse HEAD)$(git status --porcelain game src data tools | cksum | cut -d' ' -f1)
    [ "$(cat "$folder/copy/state" 2>/dev/null)" = "$state" ] && return
    dotnet build -v q -c Release src/SpeedTest > /dev/null
    if [ -d "$folder/copy/painted" ]; then tools/film_copy.sh "$folder/copy"; else tools/film_copy.sh "$folder/copy" $painted; fi
    echo "$state" > "$folder/copy/state"
}

push() { # NUMBER FILE: one more file for the branch of this part, without touching what is checked out here
    branch=home-film-part-$1 name=$(basename "$2")
    git fetch -q origin "$branch" 2>/dev/null && old=$(git rev-parse FETCH_HEAD) || old=
    export GIT_INDEX_FILE="$folder/index-$1"; rm -f "$GIT_INDEX_FILE"
    [ -z "$old" ] || git read-tree "$old"
    git update-index --add --cacheinfo "100644,$(git hash-object -w "$2"),$name"
    export GIT_AUTHOR_NAME="$(git log -1 --format=%an)" GIT_AUTHOR_EMAIL="$(git log -1 --format=%ae)"
    export GIT_COMMITTER_NAME="$GIT_AUTHOR_NAME" GIT_COMMITTER_EMAIL="$GIT_AUTHOR_EMAIL"
    new=$(git commit-tree "$(git write-tree)" ${old:+-p "$old"} -m "Film of the first screen, part $1: $name")
    unset GIT_INDEX_FILE
    for wait in 2 4 8 16 0; do git push -q origin "$new:refs/heads/$branch" && return; sleep $wait; done
    echo "$name could not be pushed. It is in $2"
}

part() { # NUMBER KIND,TICK,X,Z SPEED ASIDE EYE and the match, as the speed test needs it. Opening shows the place, Hero who is there. EYE: see FilmStrip.cs, - for the director
    number=$1 scene=$2 speed=$3 aside=$4 eye=$5; shift 5
    prepare
    tape=$folder/tape-$number.tidereplay
    [ -f "$tape" ] || dotnet run --no-build -c Release --project src/SpeedTest -- film "$@" out="$tape"
    first=0 last=$((count - 1))
    if [ -n "$LOOK" ]; then first=$((count / 2)) last=$first; elif [ -n "$PICTURES" ]; then first=${PICTURES%-*} last=${PICTURES#*-}; fi
    if [ -n "$TEST" ]; then
        rm -rf "$folder/test-$number"
        FILM_SIZE=480x270 FILM_RATE=$rate "$folder/copy/tools/film.sh" "$tape" "$folder/test-$number" "--scenes=$scene" "--shot=1,0,$seconds,$speed,$aside" --quality=High --set=Smoothing:0 --png $([ "$eye" = - ] || echo "--eye=$eye") > "$folder/test-$number.txt"
        there=$(ls "$folder/test-$number" | wc -l)
        [ "$there" = $count ] || { echo "The test of part $number has only $there of $count pictures. Was there too little memory?"; exit 1; }
        python3 tools/film_check.py "$folder/test-$number" || bad=1
        return 0
    fi
    mkdir -p "$folder/$number"
    for ((from = first; from <= last; from = to + 1)); do
        to=$(((from / pack + 1) * pack - 1)); [ $to -le "$last" ] || to=$last
        file=$(printf '%s/part-%s-%04d-%04d.mkv' "$folder" "$number" "$from" "$to")
        [ -s "$file" ] && continue
        FILM_SIZE=3840x2160 FILM_RATE=$rate "$folder/copy/tools/film.sh" "$tape" "$folder/$number" "--scenes=$scene" "--shot=1,0,$seconds,$speed,$aside" --quality=Ultra --png "--pick=$from-$to" $([ "$eye" = - ] || echo "--eye=$eye")
        for ((n = from; n <= to; n++)); do [ -s "$(printf '%s/%s/%04d.png' "$folder" "$number" "$n")" ] || { echo "Picture $n of part $number is missing"; exit 1; }; done
        [ -z "$LOOK" ] || { echo "Look at $folder/$number"; return; }
        # So near to the pictures that nobody sees a difference, and small enough for one file of a repository.
        ffmpeg -v error -y -framerate $rate -start_number "$from" -i "$folder/$number/%04d.png" -frames:v $((to - from + 1)) -vf "scale=out_color_matrix=bt601:out_range=tv,format=yuv420p" -c:v libx264 -preset medium -crf 9 -g 24 "$file.half.mkv"
        mv "$file.half.mkv" "$file"; ls -l "$file"
        [ -z "$PUSH" ] || push "$number" "$file"
    done
}

for one in "$@"; do case $one in
1) part 1 Opening,5120,1388,475 1 0.35 -     2v2 Hard from=2006 map="Great Delta" minutes=5 hour=Dusk countries=egypt,usa,russia,china ;;    # a red fortress in the river
2) part 2 Hero,22400,620,320 0.85 0.12 670,17,377,596,40,336,56\;677,16,372,607,38,356,54 1v1 Admiral from=5012 map="Storm Coast" minutes=22 hour=Dusk countries=usa,russia ;;            # a giant with a searchlight before a fortress
3) part 3 Opening,5120,478,1114 1 0.12 494,22,1098,424,-1,1151,46\;487,20.5,1093,424,-1,1148,45 1v1 Admiral from=2004 map="Coral Isles" minutes=5 hour=Dusk countries=germany,iran ;;           # a village in the evening sun
4) part 4 Opening,5120,897,1667 1 0.3 -      1v1 Admiral from=3001 map="Storm Coast" minutes=5 hour=Dusk countries=germany,iran ;;           # a grey keep by the sea
5) part 5 Hero,12820,110,1140 0.9 0.2 180,13,1134,100,6,1126,38\;180,12,1163,100,6,1163,38 1v1 Admiral from=5009 map="Storm Coast" minutes=23 hour=Dusk countries=germany,usa ;;           # warships in line cross the path of the sun
6) part 6 Opening,5120,715,431 1 0.15 806,36,452,708,8,443,40\;792,33,464,706,8,441,39 1v1 Admiral from=3002 map="Salt Coast" minutes=5 hour=Dusk countries=germany,iran ;;            # a desert fort in the water
join)
    list=$folder/join; mkdir -p "$list"
    for n in $all; do
        if [ -n "$PARTS_FROM" ]; then
            git fetch -q "$PARTS_FROM" "home-film-part-$n"
            for name in $(git ls-tree --name-only FETCH_HEAD); do [ -s "$folder/$name" ] || git show "FETCH_HEAD:$name" > "$folder/$name"; done
        fi
        for file in "$folder/part-$n"-*.mkv; do echo "file '$file'"; done > "$list/$n.txt"
        ffmpeg -v error -y -f concat -safe 0 -i "$list/$n.txt" -c copy "$list/$n.mkv"
        there=$(ffprobe -v error -count_packets -select_streams v -show_entries stream=nb_read_packets -of csv=p=0 "$list/$n.mkv" | tr -dc 0-9)
        [ "$there" = $count ] || { echo "Part $n has $there pictures and not $count"; exit 1; }
        python3 tools/film_mend.py --mend "$list/$n.mkv" # discs of light that are there for one picture only
    done
    # Each part melts into the next, and the last one into the first, so that nobody sees where it begins again. From the middle of the first part, which is home.webp, to
    # the same picture of its second showing.
    # 3200 x 1800 with as many bytes looks a little better than 3840 x 2160, and the player needs a third less time for it: see docs/film.md. QUALITY=5 before it makes the file smaller, one more is half as large again.
    step=$((seconds - fade)) inputs=() chain="" last="[0]" parts=$(wc -w <<< "$all")
    for n in $all ${all%% *}; do inputs+=(-i "$list/$n.mkv"); done
    for n in $(seq "$parts"); do chain+="$last[$n]xfade=duration=$fade:offset=$((n * step))[v$n];"; last="[v$n]"; done
    trimmed="trim=start=$((seconds / 2)):duration=$((parts * step)),setpts=PTS-STARTPTS"
    ffmpeg -v error -y "${inputs[@]}" -filter_complex "$chain$last$trimmed,scale=3200:1800:flags=lanczos,format=yuv420p[out]" -map "[out]" -r $rate -c:v libtheora -q:v "${QUALITY:-5.25}" -g 48 "$folder/home.ogv"
    # The still picture is the one with which the film begins, in full size.
    still=$folder/still.png
    ffmpeg -v error -y -i "$list/${all%% *}.mkv" -vf "select=eq(n\,$((count / 2))),scale=in_color_matrix=bt601:in_range=tv:flags=accurate_rnd+full_chroma_int+bicubic,format=rgb24" -frames:v 1 "$still"
    python3 -c "import sys; from PIL import Image; Image.open(sys.argv[1]).convert('RGB').save('game/assets/film/home.webp', quality=96, method=6)" "$still"
    cp "$folder/home.ogv" game/assets/film/
    python3 tools/film_light.py # the self-test lays the lightest places of the film behind the words of the first screen
    ls -l game/assets/film ;;
esac; done
exit ${bad:-0}
