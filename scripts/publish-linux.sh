#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$ROOT/publish/linux-x64/ReadMyMSG"

rm -rf "$OUT"
dotnet publish "$ROOT/src/ReadMyMsg/ReadMyMsg.csproj" -c Release -r linux-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "$OUT"

cp "$ROOT/LICENSE" "$ROOT/THIRD-PARTY-NOTICES.md" "$OUT/"
rm -f "$OUT"/*.pdb
chmod +x "$OUT/ReadMyMSG"

TAR="$ROOT/publish/ReadMyMSG-linux-x64.tar"
TAR_OPTS=(--owner=0 --group=0 --numeric-owner -C "$ROOT/publish/linux-x64")
rm -f "$TAR" "$TAR.gz"
tar -cf "$TAR" "${TAR_OPTS[@]}" --mode='u=rwX,go=rX' --exclude='ReadMyMSG/ReadMyMSG' ReadMyMSG
tar -rf "$TAR" "${TAR_OPTS[@]}" --mode=0755 ReadMyMSG/ReadMyMSG
gzip -9n "$TAR"
echo "Created publish/ReadMyMSG-linux-x64.tar.gz"
