#!/usr/bin/env bash
# Packs the Linux export of Sandbox Ship as the archive the Pelican egg installs, or to upload
# by SFTP: SandboxShip.x86_64 and data_Game_linuxbsd_x86_64/ at its root.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
build="$here/../godot/build/linux"
if [ ! -x "$build/SandboxShip.x86_64" ] || [ ! -d "$build/data_Game_linuxbsd_x86_64" ]; then
    echo "Pas d'export Linux : lance d'abord « cd godot/Game && godot --headless --export-release Linux »." >&2
    exit 1
fi
out="$here/sandbox-ship-server-linux.tar.gz"
tar -czf "$out" -C "$build" SandboxShip.x86_64 data_Game_linuxbsd_x86_64
echo "$out"
