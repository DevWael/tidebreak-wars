#!/bin/sh
# Development only: takes the cover of README.md anew, design/shots/cover.jpg. Take it again when units on it look different.
#   GODOT=/path/to/godot tools/cover.sh [FOLDER for the picture without a title]
# A NATO railgun ship and hovercraft run into a bay of the Coral Isles, and Domna waits on the beach. About three minutes on four processors.
set -e
cd "$(dirname "$0")/.."
folder=${1:-$(mktemp -d)}
FPS=10 LIMIT=900 tools/stage.sh "$folder" \
    "domna,1,278,594,1,100,1,190;bulwark,1,293,541,1,100,1,190;bulwark,1,294,551,1,100,1,190;bulwark,1,293,561,1,100,1,190;zeppelin,1,322,561,1,100,1,120;furnace,1,306,556,1,100,1,190;beeline,0,224,541,1,100,1,20;skiff-lancer,0,243,558,1,100,1,20;skiff-lancer,0,228,572,1,100,1,10;skiff-lancer,0,256,550,1,100,1,20;kestrel,0,190,560,1,100,1,10;kestrel,0,182,572,1,100,1,10;halberd,0,256,524,2,100,1,30" \
    "1.5,256,561,82,cover,4.6,5,46" 2400x1200 --map="Coral Isles" --countries=usa,russia --stand --aim=+15 --quality=Ultra --sun=30,-112,ffe6c4,3.7,1f5fae,cfe2ee
python3 tools/cover.py "$folder/cover.png" design/shots/cover.jpg game/fonts
echo "design/shots/cover.jpg"
