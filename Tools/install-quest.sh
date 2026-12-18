#!/bin/sh
set -eu

project_dir=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
apk="$project_dir/Builds/QuestTest.apk"
adb='/Applications/Unity/Hub/Editor/6000.7.0f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb'

if [ ! -f "$apk" ]; then
  echo "Quest APK를 찾을 수 없습니다: $apk" >&2
  exit 1
fi
if [ ! -x "$adb" ]; then
  adb=$(command -v adb || true)
fi
if [ -z "$adb" ] || [ ! -x "$adb" ]; then
  echo "adb를 찾을 수 없습니다. Unity Android Build Support를 확인하세요." >&2
  exit 1
fi

devices=$("$adb" devices | awk '$2 == "device" { print $1 }')
count=$(printf '%s\n' "$devices" | awk 'NF { n++ } END { print n+0 }')
if [ "$count" -ne 1 ]; then
  echo "USB 디버깅이 허용된 Quest가 정확히 하나 필요합니다. 현재 연결 목록:" >&2
  "$adb" devices >&2
  exit 1
fi
serial=$devices
"$adb" -s "$serial" install -r "$apk"
"$adb" -s "$serial" shell am start -n 'com.UnityTechnologies.URPBlank/com.unity3d.player.UnityPlayerGameActivity'
echo "Quest 앱을 실행했습니다. 헤드셋에서 화면을 확인하세요."
