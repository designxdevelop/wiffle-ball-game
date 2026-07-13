#!/usr/bin/env bash
set -euo pipefail

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

"$PROJECT_ROOT/scripts/unity-editor.sh" \
  -batchmode \
  -nographics \
  -projectPath "$PROJECT_ROOT" \
  -runTests \
  -testPlatform EditMode \
  -testResults "$PROJECT_ROOT/TestResults.xml" \
  -logFile "$PROJECT_ROOT/Logs/editmode-tests.log"

echo "Unity edit-mode tests passed. Results: $PROJECT_ROOT/TestResults.xml"

