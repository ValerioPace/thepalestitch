# Generates the visual modules of the kit (M2.1, D-20): faceted meshes and
# visual scenes in thepalestitch_project\shared\render\modules\, from the
# definitions in shared\level_kit\modules\. Godot without a window.
# Usage: powershell -ExecutionPolicy Bypass -File tools\kitgen\kitgen.ps1 [-Seed N] [-Variants K]
param(
    [int]$Seed = 1,
    [int]$Variants = 2,
    [string]$Godot = $(if ($env:GODOT) { $env:GODOT } else { "X:\Installations\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" })
)
$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")
dotnet build (Join-Path $root "thepalestitch_project\The Pale Stitch.csproj") -warnaserror -v q | Out-Null
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $Godot --headless --path (Join-Path $root "thepalestitch_project") res://dev/kitgen/KitGen.tscn -- "--seed=$Seed" "--variants=$Variants"
exit $LASTEXITCODE
