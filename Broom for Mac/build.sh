#!/bin/zsh
# Makes Broom.app from the source, next to this file. Needs only Apple's free Command Line Tools (xcode-select --install).
#   ./build.sh         the real app, for Macs with an Apple or an Intel chip
#   ./build.sh test    "build.noindex/Broom Test.app", which only sees made-up files, and runs the checks
set -e
cd "${0:a:h}"; mkdir -p build.noindex; W=../Broom; mode=${1:-app}
FLAGS=(-swift-version 5 -parse-as-library -suppress-warnings)

# Some Macs still have an old file from earlier Command Line Tools that stops every Swift build. Hide it from this build only, and leave it where it is.
T=/Library/Developer/CommandLineTools/usr/include/swift
if [[ "$(xcode-select -p)" == /Library/Developer/CommandLineTools && -f $T/module.modulemap && -f $T/bridging.modulemap ]]; then
  : > build.noindex/empty.modulemap
  print -r -- "{\"version\":0,\"case-sensitive\":\"false\",\"roots\":[{\"type\":\"file\",\"name\":\"$T/module.modulemap\",\"external-contents\":\"$PWD/build.noindex/empty.modulemap\"}]}" > build.noindex/overlay.yaml
  FLAGS+=(-vfsoverlay build.noindex/overlay.yaml -Xcc -ivfsoverlay -Xcc build.noindex/overlay.yaml)
fi

bundle() { # name, code name, program
  local app="build.noindex/$1.app"; rm -rf "$app"; mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
  cp "$3" "$app/Contents/MacOS/Broom"; cp source/Broom.icns source/LICENSE-*.txt source/Caprasimo.ttf $W/Quicksand.otf source/art/*.(jpg|png) "$app/Contents/Resources/"
  sed -e "s/BUNDLE_ID/$2/" -e "s/BUNDLE_NAME/$1/" source/Info.plist > "$app/Contents/Info.plist"
  xattr -cr "$app"; sign "$2" "$app"
}

# With Broom's own certificate macOS knows a new version as the same app, so its permissions stay. The certificate stays outside this folder and never goes to GitHub.
# Without it, or for the test app, only this exact build is known. codesign finds a certificate only in the list of keychains, so ours is in it while signing.
sign() { # code name, app
  local k="$HOME/Library/Application Support/Broom signing/broom.keychain-db" bad=0
  if [[ $mode == test || ! -f $k ]]; then codesign --force --sign - --identifier "$1" "$2"; return; fi
  local old=(${(f)"$(security list-keychains -d user | sed -E 's/^ *"(.*)"$/\1/')"})
  security unlock-keychain -p "$(<${k:h}/password)" "$k"; security list-keychains -d user -s $old "$k"
  codesign --force --timestamp=none --sign Broom --identifier "$1" "$2" || bad=1
  security list-keychains -d user -s $old; return $bad
}

if [[ $mode == test ]]; then
  swiftc $FLAGS -D TEST -target $(uname -m)-apple-macos13.0 source/*.swift -o build.noindex/broom-test & a=$!
  swiftc $FLAGS -D TEST -target $(uname -m)-apple-macos13.0 source/{Core,Files,Probe,Apps,Clean,Safe,Privacy,Weak,Notices}.swift tests/Checks.swift -o build.noindex/checks & b=$!
  wait $a; wait $b
  bundle "Broom Test" com.markus1525.broom.test build.noindex/broom-test
  ./tests/run.sh
else
  swiftc $FLAGS -O -target arm64-apple-macos13.0 source/*.swift -o build.noindex/broom-arm64 & a=$!
  swiftc $FLAGS -O -target x86_64-apple-macos13.0 source/*.swift -o build.noindex/broom-x86_64 & b=$!
  wait $a; wait $b
  lipo -create build.noindex/broom-arm64 build.noindex/broom-x86_64 -output build.noindex/broom
  bundle Broom com.markus1525.broom build.noindex/broom
  rm -rf Broom.app; mv build.noindex/Broom.app Broom.app; codesign --verify --strict Broom.app; echo "Made $PWD/Broom.app"
fi
