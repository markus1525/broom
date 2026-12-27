#!/bin/zsh
# Runs the checks on made-up files in a temporary folder. ./build.sh test makes the programs first.
#   tests/run.sh                 the checks
#   tests/run.sh shots FOLDER [dark|light|bigger|house-dark|house-light|house-bigger]    a picture of every page
set -e
cd "${0:a:h}/.."; H=$(mktemp -d "${TMPDIR:-/tmp}/broom-test.XXXXXX")
# macOS lists every app it has seen, so it forgets the test app and the made-up ones at the end. "build.noindex" keeps Spotlight out.
R=/System/Library/Frameworks/CoreServices.framework/Frameworks/LaunchServices.framework/Support/lsregister
trap 'find "$H" "$PWD/build.noindex" -name "*.app" -prune -exec $R -u {} \; >/dev/null 2>&1 || :; rm -rf "$H"' EXIT
if [[ $1 != shots ]]; then BROOM_HOME=$H build.noindex/checks; exit; fi
for look in ${=3:-dark light bigger house-dark house-light house-bigger}; do
  out="${2:a}/$look"; mkdir -p "$out"; h="$H/$look"; mkdir -p "$h/Broom data"
  case ${look#house-} in light) echo '{"light":"on"}';; bigger) echo '{"light":"on","bigger":"on"}';; *) echo '{}';; esac > "$h/Broom data/settings.json"
  BROOM_HOME=$h build.noindex/checks fill
  BROOM_STYLE=${look%-*} BROOM_HOME=$h BROOM_SHOTS=$out "build.noindex/Broom Test.app/Contents/MacOS/Broom" &
done
wait
