#!/usr/bin/env bash
# Generates the visual modules of the kit (M2.1, D-20): faceted meshes and
# visual scenes in thepalestitch_project/shared/render/modules/, from the
# definitions in shared/level_kit/modules/. Godot without a window.
# Usage: tools/kitgen/kitgen.sh [--seed=N] [--variants=K]   (defaults 1 and 2)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
GODOT="${GODOT:-godot}"
dotnet build "$ROOT/thepalestitch_project/The Pale Stitch.csproj" -warnaserror -v q > /dev/null
"$GODOT" --headless --path "$ROOT/thepalestitch_project" res://dev/kitgen/KitGen.tscn -- "$@"
