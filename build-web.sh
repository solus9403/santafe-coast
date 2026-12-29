#!/bin/sh
set -eu
cd "$(dirname "$0")"
"${UNITY:-/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity}" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget WebGL -executeMethod WebRelease.Build -logFile "$PWD/web.log"
