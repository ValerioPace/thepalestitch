# Generates the dressing of the roofs (M2.17, D-20): meshes and visual scene in
# thepalestitch_project\levels\prologue\, measured on rooftops_visual.tscn and
# rooftops.tscn. Godot without a window.
# Usage: powershell -ExecutionPolicy Bypass -File tools\kitgen\roofs.ps1 [-Seed N]
param(
    [int]$Seed = 7,
    [string]$Godot = $(if ($env:GODOT) { $env:GODOT } else { "X:\Installations\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" })
)
$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")
dotnet build (Join-Path $root "thepalestitch_project\The Pale Stitch.csproj") -warnaserror -v q | Out-Null
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $Godot --headless --path (Join-Path $root "thepalestitch_project") res://dev/kitgen/RoofKitGen.tscn -- "--seed=$Seed"
exit $LASTEXITCODE
