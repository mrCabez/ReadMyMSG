#!/usr/bin/env bash
set -euo pipefail
RID="${1:-osx-arm64}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$ROOT/Directory.Build.props")"
OWNER="${GITHUB_REPOSITORY_OWNER:-local}"
BUNDLE_ID="io.github.$(echo "$OWNER" | tr '[:upper:]' '[:lower:]' | tr -c 'a-z0-9\n' '-').readmymsg"
WORK="$ROOT/publish/$RID"
APP="$WORK/ReadMyMSG.app"

rm -rf "$WORK"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
dotnet publish "$ROOT/src/ReadMyMsg/ReadMyMsg.csproj" -c Release -r "$RID" --self-contained true -o "$APP/Contents/MacOS"
rm -f "$APP/Contents/MacOS/"*.pdb

sed -e "s/VERSION/$VERSION/g" -e "s/BUNDLE_ID/$BUNDLE_ID/g" "$ROOT/scripts/macos/Info.plist" > "$APP/Contents/Info.plist"
plutil -lint "$APP/Contents/Info.plist"
cp "$ROOT/src/ReadMyMsg/Assets/ReadMyMsg.icns" "$APP/Contents/Resources/ReadMyMSG.icns"
cp "$ROOT/LICENSE" "$ROOT/THIRD-PARTY-NOTICES.md" "$WORK/"

codesign --force --deep --sign - "$APP"
codesign --verify --deep --strict "$APP"

ZIP="$ROOT/publish/ReadMyMSG-macos-${RID#osx-}.zip"
rm -f "$ZIP"
(cd "$WORK" && ditto -c -k --keepParent ReadMyMSG.app "$ZIP" && zip -q "$ZIP" LICENSE THIRD-PARTY-NOTICES.md)
echo "Created ${ZIP#$ROOT/}"
