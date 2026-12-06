#!/usr/bin/env sh
# Run the Unity YAML validator through uv (never bare pip/python).
set -eu
cd "$(dirname "$0")/.."
uv run --no-project python tools/validate-unity-yaml.py Assets
