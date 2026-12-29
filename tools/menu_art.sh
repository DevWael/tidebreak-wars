#!/bin/sh
# Takes the pictures of the menus from the game itself: game/assets/menu/*.webp. See game/Stage.cs for the numbers.
#   tools/menu_art.sh FOLDER [PART...]     home victory defeat ebb loading flood tides units missions eleven twelve sharp settings; without a part, all of them
# FOLDER gets the raw pictures. It needs the same programs as tools/look.sh, and python3 with opencv.
[ $# -ge 1 ] || { sed -n '2,4s/^# *//p' "$0"; exit 2; }
here=$(cd "$(dirname "$0")" && pwd)
folder=$1; shift
export ROUGH= LIMIT="${LIMIT:-280}"
shoot() { "$here/stage.sh" "$folder" "$@" --calm > "$folder/log.txt" 2>&1; }
save() { python3 "$here/menu_art_save.py" "$folder" "$here/../game/assets/menu" "$@"; }
mkdir -p "$folder"

for part in ${*:-home victory defeat ebb loading flood tides units missions eleven twelve sharp settings}; do case $part in
home) # The sea comes in: a tank on the last wet sand, and the warship that takes over.
    shoot "halberd,0,250,240,1,100,0,50;halberd,0,252,225,1,100,0,35;lamplighter,0,220,235,1,100,0,24;lamplighter,0,176,214,1,100,0,10;skiff-lancer,0,229,208,1,100,0,20" \
        "2,248.6,243.0,18,home,1.1,5,40" 1920x1080 --quality=Ultra --level=0.12 --aim=2.5 --sun=19,-35,ffd2a0,3.6,1d4a74,e9b98c
    save home ;;
victory) # Ships on both sides, above the table with the numbers. A warm horizon would lie on the waves as a yellow net.
    shoot "lamplighter,0,196,268,1,100,0,12;lamplighter,0,204,226,1,100,0,28;lamplighter,0,170,214,1,100,0,20;lamplighter,0,166,280,1,100,0,5" \
        "2,200,250,70,victory,1.3,9,40" 1920x1080 --tide=285 --level=3 --aim=-2 --sun=18,-17,ffd9a0,3.7,1d4568,8fa3b0
    save victory ;;
defeat)
    shoot "lamplighter,0,232,244,1,12,0,70;bulwark,0,252,232,1,8,0,160;halberd,0,246,250,1,6,0,30" \
        "8,246,240,28,defeat,1.1,6,42" 1920x1080 --tide=12 --level=0 --sun=9,-100,c3cfe6,2.4,2b3f57,93a3b0
    save defeat ;;
ebb)
    shoot "bulwark,0,292,298,1,100,0,65;bulwark,0,284,282,1,100,0,65;bulwark,0,276,266,1,100,0,65;bulwark,0,270,250,1,100,0,65;mule,0,308,286,1,100,0,65;lamplighter,0,222,224,1,100,0,20" \
        "2,288,292,30,ebb,0.75,7,42" 1920x1080 --tide=60 --level=0 --sun=30,-20,fff0d8,3.0,2c5f92,cfe0e6
    save ebb ;;
loading) # The same column higher up: the lower half of that screen is full of panels.
    shoot "bulwark,0,292,298,1,100,0,65;bulwark,0,284,282,1,100,0,65;bulwark,0,276,266,1,100,0,65;bulwark,0,270,250,1,100,0,65;mule,0,308,286,1,100,0,65;lamplighter,0,222,224,1,100,0,20" \
        "2,288,292,30,loading,0.75,18.4,42" 1920x1080 --tide=60 --level=0 --aim=-2.8 --sun=30,-20,fff0d8,3.0,2c5f92,cfe0e6
    save loading ;;
flood)
    shoot "lamplighter,0,206,258,1,100,0,15;lamplighter,0,196,226,1,100,0,25;lamplighter,0,160,262,1,100,0,10;skiff-lancer,0,218,244,1,100,0,15;skiff-lancer,0,214,230,1,100,0,15" \
        "2,200,248,56,flood,1.3,16,44" 1920x1080 --tide=285 --level=3 --sun=38,-17,fff0d8,3.0,2c5f92,cfe0e6
    save flood ;;
tides) # The same place four times.
    day="--sun=34,-35,fff0d8,3.0,2c5f92,cfe0e6 --aim=3"
    shoot "bulwark,0,250,242,1,100,0,150;bulwark,0,242,229,1,100,0,150" "2,246,240,34,tide-ebb,1.1,16,40" 880x420 --tide=40 --level=0 $day
    shoot "bulwark,0,254,244,1,100,0,30;bulwark,0,249,231,1,100,0,30" "1,246,240,34,tide-rising,1.1,16,40" 880x420 --tide=155 --level=0.9 $day
    shoot "lamplighter,0,247,238,1,100,0,50" "2,246,240,34,tide-flood,1.1,16,40" 880x420 --tide=285 --level=3 $day
    shoot "lamplighter,0,247,238,1,100,0,50" "1,246,240,34,tide-falling,1.1,16,40" 880x420 --tide=425 --level=0.45 $day
    save tide-ebb tide-rising tide-flood tide-falling ;;
units) # What only one country has. UNITS="COUNTRY,UNIT,DISTANCE[,HEIGHT]" takes only these.
    for unit in ${UNITS:-egypt,crossing-rig,17 usa,ghost,36,24 france,gun-truck,17 germany,panther,17.5 pakistan,markhor,16.5 ukraine,steppe-raider,12 russia,furnace,17 china,carrier-hunter,17 north-korea,sea-tigers,14 iran,drone-truck,15}; do
        IFS=, read -r country name far aim <<X
$unit
X
        other=germany; case $country in germany|france|usa|pakistan|ukraine) other=russia ;; esac
        where="$name,0,250,241,1,100,0,66;$name,0,240,226,1,100,0,50"
        at=249.1,241.8
        [ $name = ghost ] && where="$name,0,250,205,1,100,0,60" at=257,226 # it flies on while the picture is taken
        shoot "$where" "0.5,$at,$far,own-$country,1.1,7,40" 760x520 --countries=$country,$other --level=0.12 --aim=${aim:-2.2} --sun=24,-20,ffe0b8,3.4,1d4a74,e9b98c
        save own-$country
    done ;;
missions) # Before the Mount, three commanders in a queue at the toll gate, the post on the ice, the city at night, and the two commanders before the keep.
    shoot "halberd,0,282,336,1,100,0,-50;halberd,0,268,352,1,100,0,-50;halberd,0,296,326,1,100,0,-50;gun-truck,0,290,350,1,100,0,-60" \
        "0.5,300,300,125,mission-nine1,-0.42,9,38" 1328x914 --mission=nine1 --tide=20 --level=0 --aim=9 --sun=19,-35,ffd2a0,3.6,1d4a74,e9b98c
    shoot "halberd,0,1018,900,1,100,0,130;halberd,1,1028,888,1,100,0,130;bulwark,2,1039,875,1,100,0,130" \
        "0.5,1010,912,95,mission-nine2,2.25,14,40" 1328x914 --mission=nine2 --tide=3 --level=0 --aim=4 --sun=22,100,ffd2a0,3.6,1d4a74,e9b98c
    shoot "halberd,0,800,764,1,100,0,75;gold-runner,0,782,769,1,100,0,75;gold-runner,0,766,774,1,100,0,75;gold-runner,0,750,779,1,100,0,75" \
        "0.5,772,777,46,mission-nine3,-1.78,7,40" 1328x914 --mission=nine3 --nomines --tide=20 --level=0 --aim=6 --sun=16,-35,ffd2a0,3.4,1d4a74,dfe6ee
    shoot "drawbridge,0,768,776,1,100,0,75;drawbridge,0,752,752,1,100,0,75;coil-crawler,3,812,798,1,100,0,-90;strider,3,806,742,1,100,0,-90" \
        "0.5,790,775,70,mission-nine4,-1.7,11,40" 1328x914 --mission=nine4 --tide=20 --level=0.4 --aim=8 --sun=24,-60,9fb8e8,1.1,0a1730,2c4468
    shoot "crossing-rig,0,1004,911,1,100,0,-22;halberd,1,994,903,1,100,0,-40;halberd,2,1009,920,1,100,0,-40" \
        "0.5,1006,910,26,mission-nine5,-0.92,5,54" 1328x914 --mission=nine5 --nomines --tide=20 --level=0 --aim=13 --sun=14,-60,ffc890,4.2,1d4a84,f0b08c
    save mission-nine1 mission-nine2 mission-nine3 mission-nine4 mission-nine5
    # A crate from 1962 between two armies that both have a receipt.
    shoot "bulwark,0,1188,686,1,100,0,-110;halberd,2,1156,691,1,100,0,85;sappers,0,1187,698,1,100,0,-95;riflemen,2,1159,701,1,100,0,75" \
        "0.4,1173.5,690,23,mission-ten1,0.05,5,54" 1328x914 --mission=ten1 --nomines --tide=20 --level=0 --aim=6 --sun=16,60,ffd2a0,3.8,1d4a84,e9b98c
    shoot "bulwark,0,1366,1048,1,100,0,42;bulwark,0,1358,1056,1,100,0,42;bulwark,0,1374,1040,1,100,0,42" \
        "0.1,1383,1062,60,mission-ten2,-2.3,14,46" 1328x914 --mission=ten2 --nomines --tide=20 --level=0 --aim=5 --sun=24,150,ffe2b0,3.6,1d5a94,cfe0e6
    shoot "conscripts,0,429,229,1,100,0,-20;bulwark,0,421,212,1,100,0,175;halberd,2,420,233,1,100,0,185;riflemen,2,427,219,1,100,0,20" \
        "0.05,428,223,27,mission-ten3,1.2,8,54" 1328x914 --mission=ten3 --nomines --tide=20 --level=0 --aim=10 --sun=14,150,ffcf98,3.8,2d5a94,f0c0a0
    # Everybody looks the wrong way.
    shoot "conscripts,0,373,136,1,100,0,130;grenadiers,0,368,132,1,100,0,190;strider,1,384,124,1,100,0,60" \
        "0.2,378,130,21,mission-ten4,0.1,5,52" 1328x914 --mission=ten4 --nomines --tide=20 --level=0 --aim=5 --sun=30,60,fff0d0,3.6,2d6a94,bfe0d0 --parcel=384,124,2.4,0.4
    shoot "bulwark,0,322,274,1,100,0,90;halberd,2,332,271,1,100,0,70;halberd,3,341,264,1,100,0,50;bulwark,1,312,271,1,100,0,110;bulwark,4,303,264,1,100,0,130" \
        "0.3,322,263,38,mission-ten5,0.05,9,50" 1328x914 --mission=ten5 --nomines --tide=20 --level=0 --aim=15 --sun=20,30,ffdcb0,3.8,2d5a94,f0c8b0 --parcel=329,261,0,0.3
    save mission-ten1 mission-ten2 mission-ten3 mission-ten4 mission-ten5 ;;
eleven) # The third campaign: the light that walks, the stove before the crater, a lamp in the snow, trucks in the storm, both giants at the harbour, and the light alone for the campaign.
    night=--sun=24,-60,9fb8e8,1.1,0a1730,2c4468
    shoot "splinter,0,1010,728,1,100,0,50;splinter,0,993,750,1,100,0,40;splinter,0,1030,706,1,100,0,55" \
        "0.5,1026,744,108,mission-xi1,-2.4,7,44" 1328x914 --mission=xi1 --nomines --tide=20 --day=Night --aim=19 $night
    shoot "domna,2,1180,965,1,100,0,-53;sun-chariot,0,1202,926,1,100,0,130;sun-chariot,0,1215,936,1,100,0,130;sun-chariot,0,1192,917,1,100,0,120;grenadiers,0,1208,932,1,100,0,130" \
        "0.5,1187,955,78,mission-xi2,2.5,4,50" 1328x914 --mission=xi2 --nomines --tide=20 --level=0 --aim=16 --sun=12,-140,ffc090,5.0,3a4a80,f0a078
    shoot "conscripts,0,752,840,1,100,0,-120;mule,0,726,846,1,100,0,-30;grenadiers,0,760,833,1,100,0,-150" \
        "0.5,742,822,56,mission-xi3,0.3,4,58" 1328x914 --mission=xi3 --moved=longlight,690,775,30 --nomines --tide=20 --day=Night --weather=Snow:60 --aim=18 $night
    shoot "mule,0,1240,716,1,100,0,95;mule,0,1246,700,1,100,0,95;mule,0,1238,732,1,100,0,90;sun-chariot,0,1252,722,1,100,0,90" \
        "0.5,1247,716,34,mission-xi4,2.6,7,50" 1328x914 --mission=xi4 --nomines --tide=20 --level=0 --aim=6 --weather=Sand:60 --sun=16,-150,ffb468,3.0,6a4a30,d09858
    shoot "domna,2,183,280,1,100,0,-100;sea-tigers,2,140,205,1,100,0,-90;crossing-rig,0,165,215,1,100,0,90" \
        "0.5,158,262,120,mission-xi5,3.1,5,50" 1328x914 --mission=xi5 --nomines --tide=300 --aim=30 --day=0.6 --moved=longlight,132,262,-90 --sun=10,150,ffb890,3.2,26407a,f0a488
    shoot "splinter,0,1012,815,1,100,0,-60" \
        "0.5,1040,765,82,campaign-xi,-0.5,-1,56" 1328x914 --mission=xi1 --nomines --tide=20 --day=Night --aim=26 --sun=10,-60,b8a8e0,1.6,101a40,7a5a80
    save mission-xi1 mission-xi2 mission-xi3 mission-xi4 mission-xi5 campaign-xi
    # The face of Station Eleven: its lamp, lit and out.
    for lamp in on off; do
        [ $lamp = off ] && dark=--dark || dark=
        shoot "splinter,0,1012,815,1,100,0,-60" "0.5,1040,760,30,light-$lamp,0.75,2,40" 800x900 --mission=xi1 --nomines --tide=20 --day=Night --aim=43 --sun=24,-60,b8c8f0,1.5,0a1730,2c4468 $dark
    done
    save light-on light-off ;;
twelve) # The fourth campaign: a reserved table between two armies, the village asleep, tea before the guns, a cart before an island, the open door, and for the campaign the door from far with one table before it.
    evening=--sun=15,60,ffc890,3.8,3a5a90,f0b48c
    shoot "bulwark,0,593,664,1,100,0,60;conscripts,0,597,672,1,100,0,60;mirror-tank,2,632,660,1,100,0,-70;conscripts,2,628,670,1,100,0,-70" \
        "0.5,612,664,36,mission-xii1,0.1,5,46" 1328x914 --mission=xii1 --nomines --tide=20 --level=0 --aim=2.5 --sun=24,50,ffdca8,2.6,2d6a9c,d8dcc8 "--tables=612,668,0;600,648,0;624,648,2"
    shoot "conscripts,0,769,1070,1,100,0,60;sun-chariot,0,760,1062,1,100,0,60" \
        "0.5,780,1060,34,mission-xii2,0.15,6,46" 1328x914 --mission=xii2 --nomines --tide=20 --day=Night --aim=6 --sun=30,40,b8ccf8,1.7,0a1838,34507c "--props=granny-cart,784,1066,0.6,1.8"
    shoot "sun-chariot,0,1330,900,1,100,0,-60;sun-chariot,0,1322,892,1,100,0,-60;bulwark,0,1334,888,1,100,0,-60;mirror-tank,2,1356,872,1,100,0,130;conscripts,2,1350,880,1,100,0,130;mule,2,1362,884,1,100,0,150" \
        "0.5,1342,886,34,mission-xii3,0.2,8,42" 1328x914 --mission=xii3 --nomines --tide=20 --level=0 --aim=9 --sun=36,50,ffe8c0,3.6,2d6a9c,d8dcc8 "--props=tea-cart,1342,887,0.7,1.75"
    shoot "bulwark,0,690,820,1,100,0,-90" \
        "0.5,930,340,150,mission-xii4,0,10,36" 1328x914 --mission=xii4 --nomines --tide=20 --level=0 --aim=13 $evening "--props=granny-cart,929,401,3.5,2.2;tea-cart,908,405,2.7,1.5"
    shoot "bulwark,0,752,530,1,100,0,-40;mirror-tank,1,784,524,1,100,0,-140;conscripts,0,756,522,1,100,0,-60;conscripts,1,777,522,1,100,0,-120" \
        "0.5,766,508,40,mission-xii5,0.12,6,46" 1328x914 --mission=xii5 --nomines --tide=20 --level=0 --aim=5.5 --sun=10,-60,c8b0e8,1.7,1c2a58,8a6a90 --door "--props=tea-cart,766,522,3.1,1.5"
    shoot "bulwark,0,690,520,1,100,0,0" \
        "0.5,766,520,62,campaign-xii,0.45,7,50" 1328x914 --mission=xii5 --nomines --tide=20 --level=0 --aim=9 $evening --door "--tables=752,524,0;784,528,2"
    save mission-xii1 mission-xii2 mission-xii3 mission-xii4 mission-xii5 campaign-xii ;;
sharp) # Each battle twice: the situation, and the moment of its trick, which is only seen by those who have found it.
    # The tests play it up to that second. SHARP="reef bridge" takes only these, WHEN=won or WHEN=before only one kind.
    while IFS='|' read -r when id second view aim more; do
        case " ${SHARP:-$id} " in *" $id "*) ;; *) continue ;; esac
        [ "${WHEN:-$when}" = $when ] || continue
        play=; [ $when = before ] || play=--play
        shoot "" "0.3,$view" 1328x914 --mission=$id $play --tide=$second --aim=$aim $more < /dev/null
        save "$(echo "$view" | cut -d, -f4)"
    done <<X ;;
before|bait|1|250,121,36,mission-bait,-0.9,12,48|2|
before|mortars|20|1317,799,34,mission-mortars,0.5,11,48|13|
before|reef|3|803,1308,95,mission-reef,-0.9,10,48|4|
before|bridge|38|360,336,62,mission-bridge,-1.9,12,50|3|
before|wood|152|566,114,30,mission-wood,1.0,20,52|3|
before|lift|9|1340,1297,34,mission-lift,0.8,10,50|4|
before|airships|2|214,330,66,mission-airships,-0.6,5,54|22|
before|ice|12|441,90,44,mission-ice,0.4,12,50|4|
before|soldiers|42|628,500,112,mission-soldiers,-1.5,6,50|30|
before|quiet|3|372,722,95,mission-quiet,0.9,16,50|5|
before|wall|3|400,1196,80,mission-wall,-0.4,14,50|5|
before|twenty|60|1797,407,33,mission-twenty,2.4,10,50|3|
won|bait|170|128,103,40,mission-bait-won,0.75,9,46|2|--sun=16,60,ffd2a0,3.6,1d4a74,e9b98c
won|mortars|100|1213,751,29,mission-mortars-won,2.6,13,48|5|
won|reef|164|1030,1190,60,mission-reef-won,1.3,10,48|3|
won|bridge|52|425,342,75,mission-bridge-won,-1.2,16,48|3|
won|wood|159|512,122,24,mission-wood-won,1.5,12,52|2|
won|lift|14|1352,1187,30,mission-lift-won,-2.2,9,50|19|
won|airships|188|412,216,88,mission-airships-won,2.2,9,50|24|
won|ice|112|350,103,42,mission-ice-won,-1.9,12,48|3|
won|soldiers|105|518,466,108,mission-soldiers-won,1.9,8,54|26|
won|quiet|148|408,738,58,mission-quiet-won,0.5,22,48|3|
won|wall|102|402,1192,32,mission-wall-won,1.3,18,50|5|
won|twenty|122|1744,331,38,mission-twenty-won,0.9,12,48|3|
X
settings) # One moment with every value of a setting. Each picture is slow without a graphics card, so they come in several runs.
    day="--sun=30,-35,fff0d8,3.0,2c5f92,cfe0e6" dusk="--sun=7,-100,c3cfe6,1.2,1a2a3d,5f7285"
    scene="lamplighter,0,226,236,1,40,0,60;halberd,0,250,240,1,100,0,50;bulwark,0,243,226,1,8,0,30;halberd,0,258,226,1,100,0,50"
    shoot "$scene" "3,248,242,22,x,1.1,7,40,Shadows;3.1,236,236,40,x,1.1,14,40,Water" 960x540 --level=0.12 --tide=5 $day
    shoot "$scene" "3,250,240,13,x,1.1,9,40,Shade;3.1,250,240,9,x,1.1,8,40,Filtering" 960x540 --level=0.12 --tide=5 $day
    shoot "$scene" "3,226,236,44,x,1.1,9,24,Smoothing" 960x540 --level=0.12 --tide=5 $day
    shoot "$scene" "3,240,232,26,x,1.1,8,40,Glow" 960x540 --level=0.12 --tide=5 $dusk
    # Smoke that is in the air already does not change, so every value plays its own battle.
    for value in 0 1 2; do
        shoot "lamplighter,0,222,238,1,15,0,60;bulwark,0,250,240,1,8,0,60;halberd,0,240,224,1,8,0,30" "9,244,236,30,Effects-$value,1.1,8,40" 960x540 --level=0.12 --tide=5 --set=Effects:$value $day
    done
    shoot "halberd,0,150,372,1,100,0,50" "2,150,372,60,x,0.5,16,12,UnitDetail;2.1,120,335,40,x,0.5,14,45,Scenery" 960x540 --level=0 $day
    shoot "halberd,0,250,240,1,100,0,50;halberd,0,243,226,1,100,0,30;lamplighter,0,220,235,1,100,0,24" "2,246,238,60,above,1.1,54,40" 960x540 --level=0.12 --sun=30,-35,fff0d8,3.0,2c5f92,cfe0e6
    save above; save settings ;;
esac; done
