#!/usr/bin/env bash
set -euo pipefail

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY_VERSION="$(awk '/m_EditorVersion:/ { print $2 }' "$PROJECT_ROOT/ProjectSettings/ProjectVersion.txt")"
UNITY_APP="/Applications/Unity/Hub/Editor/$UNITY_VERSION/Unity.app"
WINDOWS_SUPPORT="$UNITY_APP/Contents/PlaybackEngines/WindowsStandaloneSupport"
OUTPUT_DIR="$PROJECT_ROOT/Builds/Windows"
OUTPUT="$OUTPUT_DIR/BackyardBallPrototype.exe"

if [[ ! -d "$WINDOWS_SUPPORT" ]]; then
  echo "Windows Build Support is not installed for Unity $UNITY_VERSION."
  echo "In Unity Hub, open Installs, use Add modules for this editor, and install:"
  echo "  Windows Build Support (Mono)"
  exit 1
fi

mkdir -p "$OUTPUT_DIR"

"$PROJECT_ROOT/scripts/unity-editor.sh" \
  -batchmode \
  -nographics \
  -projectPath "$PROJECT_ROOT" \
  -buildWindows64Player "$OUTPUT" \
  -quit \
  -logFile "$PROJECT_ROOT/Logs/windows-build.log"

echo "Windows build created: $OUTPUT_DIR"
echo "Distribute the entire Windows folder, not only the .exe."
