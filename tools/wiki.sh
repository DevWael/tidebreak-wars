#!/bin/sh
# Puts the folder wiki/ into the wiki of the repository on GitHub, for the owner on the Mac:
#   tools/wiki.sh           shows what changes, asks, and sends it
#   tools/wiki.sh --yes     without the question
# It writes nothing into this repository. It needs git and python3.
set -e
here=$(cd "$(dirname "$0")/.." && pwd)
cd "$here"
address=$(git remote get-url origin)
where=$(printf '%s' "$address" | sed -E 's#^.*[:/]([^/:]+/[^/]+)$#\1#; s#\.git$##')
python3 tools/wiki.py --check > /dev/null 2>&1 || echo "Note: python3 tools/wiki.py --check still finds something. The wiki can go up all the same."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

if ! git clone --quiet "${WIKI_ADDRESS:-${address%.git}.wiki.git}" "$work/wiki" 2> "$work/problem"; then
    echo "The wiki of $where cannot be reached. One of these is the reason:"
    echo
    echo "1. The wiki is switched off. Open https://github.com/$where/settings, look for 'Features' and tick 'Wikis'."
    echo "   (A private repository needs a paid GitHub account for a wiki.)"
    echo "2. It has no first page yet. Open https://github.com/$where/wiki, press 'Create the first page', then 'Save page'."
    echo "   What stands there does not matter, this program writes over it."
    echo "3. git may not sign in on this Mac. This is what it says:"
    sed 's/^/   /' "$work/problem"
    echo
    echo "Then start tools/wiki.sh again."
    exit 1
fi

# The pages and pictures of the folder, and nothing that is only for people who write them.
find "$work/wiki" -mindepth 1 -maxdepth 1 ! -name .git -exec rm -rf {} +
cp wiki/*.md "$work/wiki/"
mkdir -p "$work/wiki/images"
cp wiki/images/* "$work/wiki/images/"
rm -f "$work/wiki/images/first.jpg"
# Pictures and links inside tables get their full address: GitHub changes only those of Markdown by itself.
python3 - "$work/wiki" "$where" <<'P'
import re, sys
from pathlib import Path
folder, where = Path(sys.argv[1]), sys.argv[2]
for page in folder.glob("*.md"):
    text = page.read_text(encoding="utf8")
    text = re.sub(r'src="images/', f'src="/{where}/wiki/images/', text)
    text = re.sub(r'href="(?!https?:|/|#)([^"]+)"', rf'href="/{where}/wiki/\1"', text)
    text = re.sub(r'\]\(images/', f'](/{where}/wiki/images/', text)
    page.write_text(text, encoding="utf8")
P

cd "$work/wiki"
git add -A
if git diff --cached --quiet; then
    echo "The wiki is already as it should be. Nothing to do."
    exit 0
fi
echo "This changes in the wiki of $where:"
git diff --cached --name-status | sed -E 's/^A\t/  new      /; s/^M\t/  changed  /; s/^D\t/  gone     /; s/^R[0-9]*\t/  renamed  /' | head -40
all=$(git diff --cached --name-only | wc -l | tr -d ' ')
[ "$all" -gt 40 ] && echo "  and $((all - 40)) more"
if [ "$1" != "--yes" ]; then
    printf 'Send it? [y/n] '
    read -r answer
    case $answer in y*|Y*) ;; *) echo "Nothing was sent."; exit 0 ;; esac
fi
git -c user.name="$(git -C "$here" log -1 --format=%an)" -c user.email="$(git -C "$here" log -1 --format=%ae)" commit --quiet -m "The wiki as it is in the game"
git push --quiet
echo "Done: https://github.com/$where/wiki"
