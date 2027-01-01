#!/usr/bin/env bash
# Builds, tests and packages the mod.
# Usage: ./build.sh <game Managed folder> <MelonLoader folder>   (needs the .NET 8 SDK, Mono, jq and zip)
set -euo pipefail
cd "$(dirname "$0")"
managed=$(realpath "$1"); loader=$(realpath "$2")
dotnet test tests/Infection.Core.Tests --nologo -v q
dotnet build src/Infection.Plugin -c Release --nologo -v q -p:GameManagedPath="$managed" -p:MelonLoaderPath="$loader/net35"
dotnet build tools/ContractCheck -c Release --nologo -v q
dll=src/Infection.Plugin/bin/Release/netstandard2.1/MimesisInfection.dll
mono tools/ContractCheck/bin/Release/net472/ContractCheck.exe "$dll" "$managed" "$loader/net35"
mkdir -p release && cp "$dll" release/
echo "Built $(./package.sh)"
