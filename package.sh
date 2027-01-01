#!/usr/bin/env bash
# Makes the install zip from release/ and prints its path. Needs no game files, so GitHub can run it.
set -euo pipefail
cd "$(dirname "$0")"
version=$(jq -er .version_number manifest.json)
# The assembly version is stored as UTF-16 in the DLL's file details.
if ! iconv -f UTF-16LE -t UTF-8 -c release/MimesisInfection.dll | grep -aqF "$version.0" &&
   ! tail -c +2 release/MimesisInfection.dll | iconv -f UTF-16LE -t UTF-8 -c | grep -aqF "$version.0"; then
  echo "release/MimesisInfection.dll is not version $version. Run build.sh first." >&2
  exit 1
fi
zip="dist/Lordfulger-Mimesis_Infection-$version.zip"
rm -rf dist && mkdir -p dist/package/Mods
cp release/MimesisInfection.dll dist/package/Mods/
cp README.md manifest.json assets/icon.png dist/package/
(cd dist/package && zip -qr "../../$zip" .)
echo "$zip"
