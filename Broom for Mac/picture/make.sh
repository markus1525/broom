#!/bin/zsh
# Draws the inside of a Mac for the health check, and the board of the Safety page (safe-*). Needs the free .NET SDK (dotnet). About 12 minutes. ONLY=light-good draws one picture of the Safety board.
#   zsh picture/make.sh FOLDER [QUALITY]     100 is the full quality, 25 a quick look. The desk-* files are for a Mac without a battery
set -e
to=${1:a}; q=${2:-100}; here=${0:a:h}; T=$(mktemp -d); trap 'rm -rf "$T"' EXIT; mkdir -p "$to" "$T/desk" "$T/safe"; cp "$here/Mac.cs" "$here/Safety.cs" "$T"
# The drawing program is the one of Broom for Windows. Only the board and the way to save a file are different.
python3 - "$here/../../Broom/source/art/Render.cs" "$T/Render.cs" <<'P'
import sys
s = open(sys.argv[1], newline='').read()
for a, b in (('using System.Drawing; using System.Drawing.Imaging; ', ''), ('static class Render', 'static partial class Render'), ('Board(); Picture', '{ if (Environment.GetEnvironmentVariable("BOARD") == "safety") SafetyBoard(); else MacBoard(); } Picture')): assert a in s; s = s.replace(a, b)
i, j = s.index('    static void Save('), s.index('    static double[][] cover'); open(sys.argv[2], 'w').write(s[:i] + s[j:])
P
echo '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net$(BundledNETCoreAppTargetFrameworkVersion)</TargetFramework></PropertyGroup></Project>' > "$T/draw.csproj"
dotnet build "$T" -c Release -o "$T/out" --nologo -v q >/dev/null
states=dark-off,dark-care,dark-good,dark-warn,dark-busy,light-off,light-care,light-good,light-warn,light-busy
BOARD=safety "$T/out/draw" "$T/safe" $q 2 ${ONLY:-$states}
for f in "$T"/safe/*; do cp "$f" "$to/safe-${f:t}"; done; [[ -n $ONLY ]] && exit
"$T/out/draw" "$to" $q 2
"$T/out/draw" "$T/desk" $q 2 $states desk >/dev/null
for f in "$T"/desk/*; do cp "$f" "$to/desk-${f:t}"; done
