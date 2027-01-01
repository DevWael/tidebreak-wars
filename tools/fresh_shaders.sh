#!/bin/sh
# Godot imports a .glsl again only when that file itself has changed, and not when a file that it includes has. Then the game goes on with the old ground
# and nobody is told. This takes away what was imported before the newest of its parts, so that the next --import makes it anew. Called before each import.
#   tools/fresh_shaders.sh [--look]     --look takes nothing away, says what is old, and ends with 1 then: for tools/parts.py
look=$1 old=0
cd "$(dirname "$0")/../game" || exit 1
parts() { sed -n 's/^#include "\([^"]*\)".*/\1/p' "$1" | while read -r part; do [ -f "$part" ] && { echo "$part"; parts "$part"; }; done; }
for shader in *.glsl; do
    for made in .godot/imported/"$shader"-*.res; do
        [ -f "$made" ] || continue
        for part in $(parts "$shader"); do
            [ "$part" -nt "$made" ] && {
                old=1
                [ "$look" = --look ] && { echo "$shader was imported before $part changed: import the game first"; break; }
                rm -f "$made" "${made%.res}.md5"; echo "$shader is imported again: $part is newer"; break
            }
        done
    done
done
[ "$look" != --look ] || exit $old
