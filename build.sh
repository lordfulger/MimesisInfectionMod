#!/usr/bin/env bash
# Builds, tests and packages the mod.
# Usage: ./build.sh <game Managed folder> <MelonLoader folder>   (needs the .NET 8 SDK, Mono and zip)
set -euo pipefail
cd "$(dirname "$0")"
managed=$(realpath "$1"); loader=$(realpath "$2")
dotnet test tests/Infection.Core.Tests --nologo -v q
dotnet build src/Infection.Plugin -c Release --nologo -v q -p:GameManagedPath="$managed" -p:MelonLoaderPath="$loader/net35"
dotnet build tools/ContractCheck -c Release --nologo -v q
dll=src/Infection.Plugin/bin/Release/netstandard2.1/MimesisInfection.dll
mono tools/ContractCheck/bin/Release/net472/ContractCheck.exe "$dll" "$managed" "$loader/net35"
rm -rf dist && mkdir -p dist/package/Mods
cp "$dll" dist/package/Mods/
cp README.md manifest.json assets/icon.png dist/package/
(cd dist/package && zip -qr ../Lordfulger-Mimesis_Infection-0.1.0.zip .)
echo "Built dist/Lordfulger-Mimesis_Infection-0.1.0.zip"
