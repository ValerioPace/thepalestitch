#!/usr/bin/env bash
# Generates the dressing of the roofs (M2.17, D-20): meshes and visual scene in
# thepalestitch_project/levels/prologue/, measured on rooftops_visual.tscn and
# rooftops.tscn. Godot without a window.
# Usage: tools/kitgen/roofs.sh [--seed=N]   (default 7)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
GODOT="${GODOT:-godot}"
dotnet build "$ROOT/thepalestitch_project/The Pale Stitch.csproj" -warnaserror -v q > /dev/null
"$GODOT" --headless --path "$ROOT/thepalestitch_project" res://dev/kitgen/RoofKitGen.tscn -- "$@"
