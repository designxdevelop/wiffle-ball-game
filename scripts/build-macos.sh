#!/usr/bin/env bash
set -euo pipefail

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUTPUT="$PROJECT_ROOT/Builds/BackyardBallPrototype.app"

"$PROJECT_ROOT/scripts/unity-editor.sh" \
  -batchmode \
  -nographics \
  -projectPath "$PROJECT_ROOT" \
  -buildOSXUniversalPlayer "$OUTPUT" \
  -quit \
  -logFile "$PROJECT_ROOT/Logs/macos-build.log"

echo "macOS build created: $OUTPUT"

