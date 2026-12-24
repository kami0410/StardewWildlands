#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet build StardewWildlands.sln -m:1 -c Release
dotnet run --project tests -c Release --no-build
python3 tools/package.py
