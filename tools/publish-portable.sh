#!/usr/bin/env sh
set -eu

for rid in win-x64 linux-x64 osx-x64; do
    dotnet publish -c Release -r "$rid" --self-contained true \
        -p:PublishSingleFile=true \
        -p:DebugSymbols=false \
        -p:DebugType=None \
        -o "publish/$rid"
done
