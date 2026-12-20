#!/bin/sh
# Builds XpertPlay.app for Apple Silicon Macs: the server, the web client and a menu bar launcher.
# Usage: packaging/macos/build.sh [output dir]   (run from anywhere; jellyfin-web must sit next to this repo)
# Needs the .NET 10 SDK (DOTNET, default ~/.dotnet/dotnet), Node 24 on PATH and Xcode's swiftc.
# FFmpeg: put ffmpeg and ffprobe in packaging/macos/ffmpeg/ to bundle them, and keep FFMPEG-NOTICE.txt naming
# that build and its source. Releases bundle jellyfin-ffmpeg 8.1.3-2 portable macarm64 from
# github.com/jellyfin/jellyfin-ffmpeg/releases. Without it the app uses Homebrew's /opt/homebrew/bin/ffmpeg.
set -eu

HERE=$(cd "$(dirname "$0")" && pwd)
SERVER_REPO=$(cd "$HERE/../.." && pwd)
WEB_REPO=$(cd "$SERVER_REPO/../jellyfin-web" && pwd)
OUT=${1:-"$SERVER_REPO/build/macos"}
DOTNET=${DOTNET:-"$HOME/.dotnet/dotnet"}
VERSION=$(sed -n 's/.*AssemblyVersion("\(.*\)").*/\1/p' "$SERVER_REPO/SharedVersion.cs")
# XpertPlay's own build of that version: releases are tagged xpertplay-v$VERSION-$RELEASE. Bump RELEASE for each one.
RELEASE=$(cat "$HERE/RELEASE")

APP="$OUT/XpertPlay.app"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

echo "Server $VERSION, XpertPlay release $VERSION-$RELEASE"
DOTNET_CLI_TELEMETRY_OPTOUT=1 "$DOTNET" publish "$SERVER_REPO/Jellyfin.Server/Jellyfin.Server.csproj" \
	-c Release -r osx-arm64 --self-contained true -p:DebugSymbols=false -p:DebugType=none \
	-o "$APP/Contents/MacOS" -v q -nologo

echo "Web client"
(cd "$WEB_REPO" && XPERTPLAY_VERSION="$VERSION-$RELEASE" npm run build:production >/dev/null)
cp -R "$WEB_REPO/dist" "$APP/Contents/Resources/web"

echo "Launcher"
swiftc -O -target arm64-apple-macos13.0 "$HERE/XpertPlay.swift" -o "$APP/Contents/MacOS/XpertPlay"
sed -e "s/XPRELEASE/$VERSION-$RELEASE/g" -e "s/VERSION/$VERSION/g" "$HERE/Info.plist" > "$APP/Contents/Info.plist"
cp "$HERE/AppIcon.icns" "$HERE/MenuBarIcon.png" "$APP/Contents/Resources/"
cp "$SERVER_REPO/LICENSE" "$APP/Contents/Resources/LICENSE.txt"
if [ -x "$HERE/ffmpeg/ffmpeg" ]; then
	cp "$HERE/ffmpeg/ffmpeg" "$HERE/ffmpeg/ffprobe" "$APP/Contents/MacOS/"
	cp "$HERE/FFMPEG-NOTICE.txt" "$APP/Contents/Resources/"
fi

# Sign the whole bundle (ad hoc unless SIGN_IDENTITY is set) so macOS ties the server to this app.
# Without it, privacy settings such as Local Network access are not applied, and apps cannot discover the server.
codesign --force --deep --sign "${SIGN_IDENTITY:--}" --identifier in.xpertxyz.xpertplay.server "$APP"
codesign --verify --deep --strict "$APP"

echo "Built $APP"
