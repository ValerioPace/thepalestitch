#!/usr/bin/env bash
# Verification of The Pale Stitch: build, unit tests, gameplay scenarios.
# Usage: tools/verify.sh [--quick] [--scenarios=a,b] [--runs=N]
#   (no option)       full verify: every scenario (GODOT=/path/to/godot to choose the engine)
#   --quick           quick check of CLAUDE.md §5.1 (D-37): build, unit tests, import,
#                     golden runs (10 seeds per route) and only the scenarios named
#                     with --scenarios; no other scenario
#   --scenarios=a,b   with --quick, extra scenarios by name (each one "contains", Guide §29.2)
#   --runs=N          passes --runs=N to the scenario runner (bench in two stages: 30, then 50)
# Exit code 0 only if every step is green. Report in verify-report/.
set -u
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
GODOT="${GODOT:-godot}"
REPORT="$ROOT/verify-report"
# Golden runs of the quick check (Guide §29.4): the one list, identical in tools/verify.ps1.
GOLDEN_SCENARIOS="playability_reference,playability_careless,group_playability"
QUICK=0
EXTRA=""
RUNS=""
for arg in "$@"; do
  case "$arg" in
    --quick) QUICK=1 ;;
    --scenarios=*) EXTRA="${arg#--scenarios=}" ;;
    --runs=*) RUNS="${arg#--runs=}" ;;
    *) echo "Unknown option: $arg (use --quick, --scenarios=a,b, --runs=N)"; exit 2 ;;
  esac
done
if [ -n "$EXTRA" ] && [ "$QUICK" -eq 0 ]; then echo "--scenarios needs --quick (the full verify runs every scenario)"; exit 2; fi
if [ -n "$RUNS" ] && ! [[ "$RUNS" =~ ^[1-9][0-9]*$ ]]; then echo "--runs needs a positive integer"; exit 2; fi
if [ "$QUICK" -eq 1 ]; then NAME="QUICK"; else NAME="VERIFY"; fi
RUNNER_ARGS=(--report="$REPORT")
if [ "$QUICK" -eq 1 ]; then RUNNER_ARGS+=(--scenario="$GOLDEN_SCENARIOS${EXTRA:+,$EXTRA}"); fi
if [ -n "$RUNS" ]; then RUNNER_ARGS+=(--runs="$RUNS"); fi
STARTED=$(date +%s)
mkdir -p "$REPORT"
FAILED=0
step() { printf '\n== %s\n' "$1"; }

step "1/4 Build (warnings are errors)"
if dotnet build "$ROOT/thepalestitch_project/The Pale Stitch.csproj" -warnaserror -nologo -v q > "$REPORT/build.log" 2>&1; then
  echo "OK"; else echo "FAILED (see $REPORT/build.log)"; FAILED=1; fi

step "2/4 Unit tests"
if dotnet run --project "$ROOT/tests/ThePaleStitch.Tests" > "$REPORT/unit-tests.log" 2>&1; then
  tail -1 "$REPORT/unit-tests.log"; else grep -E "FAILED|Unit tests" "$REPORT/unit-tests.log"; FAILED=1; fi

step "3/4 Import resources"
"$GODOT" --headless --path "$ROOT/thepalestitch_project" --import > "$REPORT/import.log" 2>&1
echo "done"

if [ "$QUICK" -eq 1 ]; then
  step "4/4 Golden runs and named scenarios (headless, simulated time): ${RUNNER_ARGS[1]#--scenario=}"
else
  step "4/4 Gameplay scenarios (headless, simulated time)"
fi
"$GODOT" --headless --fixed-fps 144 --path "$ROOT/thepalestitch_project" res://dev/ScenarioRunner.tscn -- "${RUNNER_ARGS[@]}" > "$REPORT/scenarios.log" 2>&1
CODE=$?
grep -E "FAIL|Scenarios:" "$REPORT/scenarios.log"
# Known engine defect, tolerated by exact text only and always reported (Guide §29):
# Godot issue #110724, the Jolt job pool overflows now and then under --headless --fixed-fps.
# Games are unaffected (golden runs identical). Remove this exception when Godot fixes it.
KNOWN='^WARNING: Jolt Physics job system exceeded the maximum number of jobs'
KNOWN_COUNT=$(grep -cE "$KNOWN" "$REPORT/scenarios.log")
NOISE=$(grep -E "^(ERROR|WARNING|SCRIPT ERROR)" "$REPORT/scenarios.log" | grep -cvE "$KNOWN")
if [ "$CODE" -ne 0 ]; then FAILED=1; fi
if [ "$KNOWN_COUNT" -ne 0 ]; then echo "Known engine warning tolerated (Godot #110724, Jolt job pool): $KNOWN_COUNT"; fi
if [ "$NOISE" -ne 0 ]; then echo "Engine errors/warnings in the log: $NOISE"; grep -E "^(ERROR|WARNING|SCRIPT ERROR)" "$REPORT/scenarios.log" | grep -vE "$KNOWN" | sort | uniq -c; FAILED=1; fi

ELAPSED=$(( $(date +%s) - STARTED ))
echo
printf 'Duration: %dm %02ds\n' $((ELAPSED / 60)) $((ELAPSED % 60))
if [ "$FAILED" -eq 0 ]; then echo "$NAME: GREEN"; else echo "$NAME: RED"; fi
exit $FAILED
