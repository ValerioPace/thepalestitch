<#
.SYNOPSIS
  Verification of The Pale Stitch: build, unit tests, gameplay scenarios.

.DESCRIPTION
  1. Builds the game's C# with warnings treated as errors.
  2. Runs the unit tests (tests/ThePaleStitch.Tests).
  3. Imports the project's resources (needed after new files and in a new worktree).
  4. Runs the gameplay scenarios headless, in simulated time: all of them, or with
     -Quick only the golden runs and the scenarios named with -Scenarios.
  Exit code 0 only when every step is green. Report and logs in verify-report\.

.PARAMETER Godot
  Path of the Godot .NET *console* executable (it prints to the terminal).

.PARAMETER Quick
  Quick check of CLAUDE.md §5.1 (D-37): build, unit tests, import, golden runs
  (10 seeds per route) and only the scenarios named with -Scenarios.

.PARAMETER Scenarios
  With -Quick, extra scenarios by name (each one "contains", Guide §29.2).

.PARAMETER Runs
  Passes --runs=N to the scenario runner (bench in two stages: 30, then 50).

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\verify.ps1

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\verify.ps1 -Quick -Scenarios scene_reload_survives_gc,group_yard_loads
#>
param(
    [string]$Godot = $(if ($env:GODOT) { $env:GODOT } else { "X:\Installations\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" }),
    [switch]$Quick,
    [string[]]$Scenarios = @(),
    [int]$Runs = 0
)

# Golden runs of the quick check (Guide §29.4): the one list, identical in tools/verify.sh.
$GoldenScenarios = "playability_reference,playability_careless,group_playability"

$Root = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $Root "thepalestitch_project"
$Report = Join-Path $Root "verify-report"
$Failed = $false
$Name = if ($Quick) { "QUICK" } else { "VERIFY" }

# -Scenarios a,b arrives as an array; "a,b" in quotes as one string: both become one list.
$Extra = (@($Scenarios) -join ",").Split(",", [System.StringSplitOptions]::RemoveEmptyEntries) -join ","
if ($Extra -and -not $Quick) { Write-Host "-Scenarios needs -Quick (the full verify runs every scenario)" -ForegroundColor Red; exit 2 }
if ($Runs -lt 0) { Write-Host "-Runs needs a positive integer" -ForegroundColor Red; exit 2 }
$RunnerArgs = @("--report=$Report")
$Selection = $GoldenScenarios
if ($Extra) { $Selection = "$GoldenScenarios,$Extra" }
if ($Quick) { $RunnerArgs += "--scenario=$Selection" }
if ($Runs -gt 0) { $RunnerArgs += "--runs=$Runs" }

function Step($text) { Write-Host ""; Write-Host "== $text" -ForegroundColor Cyan }
function Run($exe, [string[]]$arguments, $log) {
    & $exe @arguments *>&1 | ForEach-Object { "$_" } | Out-File -Encoding utf8 $log
    return $LASTEXITCODE
}

if (-not (Test-Path $Godot)) { Write-Host "Godot not found: $Godot (use -Godot or set GODOT)" -ForegroundColor Red; exit 2 }
$Started = Get-Date
New-Item -ItemType Directory -Force -Path $Report | Out-Null

Step "1/4 Build (warnings are errors)"
$code = Run "dotnet" @("build", (Join-Path $Project "The Pale Stitch.csproj"), "-warnaserror", "-nologo", "-v", "q") (Join-Path $Report "build.log")
if ($code -eq 0) { Write-Host "OK" } else { Write-Host "FAILED (see verify-report\build.log)" -ForegroundColor Red; $Failed = $true }

Step "2/4 Unit tests"
$log = Join-Path $Report "unit-tests.log"
$code = Run "dotnet" @("run", "--project", (Join-Path $Root "tests\ThePaleStitch.Tests")) $log
if ($code -eq 0) { Get-Content $log -Tail 1 } else { Select-String -Path $log -Pattern "FAILED|Unit tests" | ForEach-Object { $_.Line }; $Failed = $true }

Step "3/4 Import resources"
Run $Godot @("--headless", "--path", $Project, "--import") (Join-Path $Report "import.log") | Out-Null
Write-Host "done"

if ($Quick) { Step "4/4 Golden runs and named scenarios (headless, simulated time): $Selection" }
else { Step "4/4 Gameplay scenarios (headless, simulated time)" }
$log = Join-Path $Report "scenarios.log"
$code = Run $Godot (@("--headless", "--fixed-fps", "144", "--path", $Project, "res://dev/ScenarioRunner.tscn", "--") + $RunnerArgs) $log
Select-String -Path $log -Pattern "FAIL|Scenarios:" | ForEach-Object { $_.Line }
# Known engine defect, tolerated by exact text only and always reported (Guide §29):
# Godot issue #110724, the Jolt job pool overflows now and then under --headless --fixed-fps.
# Games are unaffected (golden runs identical). Remove this exception when Godot fixes it.
$known = "^WARNING: Jolt Physics job system exceeded the maximum number of jobs"
$knownCount = @(Select-String -Path $log -Pattern $known).Count
$noise = @(Select-String -Path $log -Pattern "^(ERROR|WARNING|SCRIPT ERROR)" | Where-Object { $_.Line -notmatch $known })
if ($code -ne 0) { $Failed = $true }
if ($knownCount -gt 0) { Write-Host "Known engine warning tolerated (Godot #110724, Jolt job pool): $knownCount" -ForegroundColor Yellow }
if ($noise.Count -gt 0) {
    Write-Host "Engine errors/warnings in the log: $($noise.Count)" -ForegroundColor Red
    $noise | ForEach-Object { $_.Line } | Group-Object | ForEach-Object { "{0,4} {1}" -f $_.Count, $_.Name }
    $Failed = $true
}

$elapsed = (Get-Date) - $Started
Write-Host ""
Write-Host ("Duration: {0}m {1:00}s" -f [int][math]::Floor($elapsed.TotalMinutes), $elapsed.Seconds)
if ($Failed) { Write-Host "${Name}: RED" -ForegroundColor Red; exit 1 } else { Write-Host "${Name}: GREEN" -ForegroundColor Green; exit 0 }
