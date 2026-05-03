#!/usr/bin/env bash
set -euo pipefail

dotnet restore Mihira.sln
dotnet build Mihira.sln -c Release --no-restore
dotnet test Mihira.sln -c Release --no-build

