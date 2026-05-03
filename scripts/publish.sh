#!/usr/bin/env bash
set -euo pipefail

RUNTIME="${1:-linux-x64}"

dotnet publish ./Mihira.App/Mihira.App.csproj \
  -c Release \
  -r "$RUNTIME" \
  --self-contained true \
  /p:PublishSingleFile=true

echo "发布完成：Mihira.App/bin/Release/net8.0/$RUNTIME/publish/"

