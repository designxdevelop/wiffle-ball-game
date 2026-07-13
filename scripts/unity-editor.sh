#!/usr/bin/env bash
set -euo pipefail

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY_VERSION="$(awk '/m_EditorVersion:/ { print $2 }' "$PROJECT_ROOT/ProjectSettings/ProjectVersion.txt")"
UNITY_EDITOR="/Applications/Unity/Hub/Editor/$UNITY_VERSION/Unity.app/Contents/MacOS/Unity"

if [[ ! -x "$UNITY_EDITOR" ]]; then
  echo "Unity $UNITY_VERSION is not installed at:"
  echo "$UNITY_EDITOR"
  exit 1
fi

exec "$UNITY_EDITOR" "$@"

