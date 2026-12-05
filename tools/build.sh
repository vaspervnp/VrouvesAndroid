#!/bin/bash
# Builds the Android app from WSL with the Windows .NET SDK of Visual Studio 2026:
#   tools/build.sh [Debug|Release] [free]
# With "free" it builds Let's Go For Vrouves Free (com.revive8bit.vrouves.free, with ads)
# into build/VrouvesFree-<config>.apk (and .aab).
# The Release build cannot strip the native libraries on a \\wsl.localhost path, so the
# sources are mirrored to a folder on the Windows side (%LOCALAPPDATA%\Temp\VrouvesAndroid-build,
# which keeps its own bin/ and obj/ between builds) and built there with tools\build.cmd.
# The APK (and, for Release, the Google Play bundle) is copied to build/.
set -e
cd "$(dirname "$0")/.."
CFG=${1:-Debug}
FLAVOR=${2:-}
if [ "$FLAVOR" = free ]; then PKG=com.revive8bit.vrouves.free; NAME=VrouvesFree; SUB=free/; else PKG=com.revive8bit.vrouves; NAME=Vrouves; SUB=; fi
WIN_TEMP=$(wslpath "$(cmd.exe /c 'echo %LOCALAPPDATA%' 2>/dev/null | tr -d '\r')")/Temp
W=$WIN_TEMP/VrouvesAndroid-build
mkdir -p "$W"
rsync -a --delete --exclude=.git --exclude=bin --exclude=obj --exclude=build ./ "$W/"
(cd "$W" && cmd.exe /c "tools\\build.cmd $CFG $FLAVOR")
OUT="$W/Vrouves/bin/$SUB$CFG/net10.0-android"
mkdir -p build
cp "$OUT/$PKG-Signed.apk" "build/$NAME-$CFG.apk"
if [ "$CFG" = Release ]; then cp "$OUT/$PKG-Signed.aab" "build/$NAME-Release.aab"; fi
ls -la build/
