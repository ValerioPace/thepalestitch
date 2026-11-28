#!/usr/bin/env bash
# Installs the toolchain of The Pale Stitch in a fresh Linux cloud session
# (Ubuntu 24.04, root): .NET SDK 10 with the net8.0 packs, and Godot 4.7.2 .NET
# headless. Idempotent: run it again and it only checks what is already there.
#
# Usage:  tools/setup-cloud.sh            install and check
#         tools/setup-cloud.sh --verify   install, check, then run tools/verify.sh
#
# Why these sources: in the cloud sandbox nuget.org and the Microsoft download
# servers are blocked, while the Ubuntu archive and GitHub releases are reachable.
# The Godot NuGet packages ship inside the Godot zip and are used as the only
# package source (the tests need no NuGet package, ADR-011).
# Not for the committente's Windows PC: there the toolchain is already installed.
set -euo pipefail

GODOT_VERSION="4.7.2"
GODOT_DIR="/opt/godot"
GODOT_ZIP="Godot_v${GODOT_VERSION}-stable_mono_linux_x86_64.zip"
GODOT_URL="https://github.com/godotengine/godot/releases/download/${GODOT_VERSION}-stable/${GODOT_ZIP}"
GODOT_BIN="${GODOT_DIR}/Godot_v${GODOT_VERSION}-stable_mono_linux.x86_64"
APT_PACKAGES="dotnet-sdk-10.0 dotnet-targeting-pack-8.0 aspnetcore-targeting-pack-8.0 dotnet-runtime-8.0 aspnetcore-runtime-8.0 unzip"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"

say() { printf '== %s\n' "$1"; }

if [ "$(id -u)" -ne 0 ]; then SUDO="sudo"; else SUDO=""; fi
export DEBIAN_FRONTEND=noninteractive DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

say "1/4 .NET SDK 10 and net8.0 packs (Ubuntu archive)"
if dotnet --list-sdks 2>/dev/null | grep -q '^10\.' && ls -d /usr/lib/dotnet/packs/Microsoft.AspNetCore.App.Ref/8.0.* > /dev/null 2>&1; then
    echo "already installed"
else
    $SUDO apt-get update -qq
    # shellcheck disable=SC2086
    $SUDO apt-get install -y -qq $APT_PACKAGES > /tmp/setup-cloud-apt.log 2>&1 \
        || { tail -20 /tmp/setup-cloud-apt.log; exit 1; }
fi
dotnet --list-sdks | sed 's/^/  sdk /'

say "2/4 Godot ${GODOT_VERSION} .NET (GitHub release)"
if [ -x "$GODOT_BIN" ] && "$GODOT_BIN" --headless --version 2>/dev/null | grep -q "^${GODOT_VERSION}\.stable\.mono"; then
    echo "already installed"
else
    TMP="$(mktemp -d)"
    curl -fsSL -o "$TMP/$GODOT_ZIP" "$GODOT_URL"
    unzip -q "$TMP/$GODOT_ZIP" -d "$TMP"
    $SUDO rm -rf "$GODOT_DIR"
    $SUDO mkdir -p "$GODOT_DIR"
    $SUDO cp -r "$TMP/Godot_v${GODOT_VERSION}-stable_mono_linux_x86_64/." "$GODOT_DIR/"
    rm -rf "$TMP"
fi
$SUDO ln -sf "$GODOT_BIN" /usr/local/bin/godot
echo "  $(godot --headless --version 2>/dev/null | tail -1)"

say "3/4 NuGet source: the Godot packages shipped in the zip"
mkdir -p "$HOME/.nuget/NuGet"
cat > "$HOME/.nuget/NuGet/NuGet.Config" <<EOF
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="GodotSharp" value="${GODOT_DIR}/GodotSharp/Tools/nupkgs" />
  </packageSources>
</configuration>
EOF
echo "  $HOME/.nuget/NuGet/NuGet.Config"

say "4/4 Check"
dotnet build "$ROOT/thepalestitch_project/The Pale Stitch.csproj" -nologo -v q > /tmp/setup-cloud-build.log 2>&1 \
    || { tail -20 /tmp/setup-cloud-build.log; echo "SETUP: build failed"; exit 1; }
echo "  build OK"
echo "SETUP: READY (godot and dotnet on PATH; run GODOT=godot bash tools/verify.sh)"

if [ "${1:-}" = "--verify" ]; then
    GODOT=godot bash "$ROOT/tools/verify.sh"
fi
