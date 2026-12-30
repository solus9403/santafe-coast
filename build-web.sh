#!/bin/sh
set -eu
cd "$(dirname "$0")"
car=Assets/Resources/Car.bytes
mkdir -p Library
backup=Library/CoastOriginal.bytes
if test -f "$backup"; then echo "Restore $backup before rebuilding"; exit 1; fi
python3 webmesh.py "$car" Library/WebCar.bytes
cp "$car" "$backup"
trap 'mv "$backup" "$car"' EXIT
mv Library/WebCar.bytes "$car"
"${UNITY:-/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity}" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget WebGL -executeMethod WebRelease.Build -logFile "$PWD/web.log"
