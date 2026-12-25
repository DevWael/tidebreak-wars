#!/bin/sh
# gc.sh "message": commit staged changes with the author and committer of the newest commit on main
export GIT_AUTHOR_NAME="$(git log -1 --format=%an origin/main)" GIT_AUTHOR_EMAIL="$(git log -1 --format=%ae origin/main)" GIT_COMMITTER_NAME="$(git log -1 --format=%cn origin/main)" GIT_COMMITTER_EMAIL="$(git log -1 --format=%ce origin/main)"
git commit -q -m "$1" && git log -1 --format='%h %s'
