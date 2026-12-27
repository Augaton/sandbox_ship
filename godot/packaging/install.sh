#!/usr/bin/env bash
# Installs the Linux export for the player alone: no administrator rights, the game in
# ~/.local/share/SandboxShip, a launcher in the applications menu, an optional shortcut on the
# desktop. It is the Linux side of the Windows installer (SandboxShip.iss), step for step:
# the dependency check, the folder, the display, then the copy. Run it from the unpacked archive.
#
#   ./install.sh                       asks each question
#   ./install.sh --yes                 the defaults, no question
#   ./install.sh --dir DIR             install into DIR
#   ./install.sh --display windowed|fullscreen|borderless
#   ./install.sh --scale auto|0.75|0.9|1|1.1|1.25|1.5
#   ./install.sh --desktop             also a shortcut on the desktop
#   ./install.sh --uninstall           remove the game; the saves and settings stay
#
# The settings file is written only when none exists and an answer differs from the game's
# default; a player coming back keeps theirs.
set -eu

here="$(dirname "$(realpath "$0")")"
dir="${XDG_DATA_HOME:-$HOME/.local/share}/SandboxShip"
apps="${XDG_DATA_HOME:-$HOME/.local/share}/applications"
user="${XDG_DATA_HOME:-$HOME/.local/share}/godot/app_userdata/Sandbox Ship"
display=windowed scale=auto desktop=0 yes=0 uninstall=0 asked_dir=0
[ -t 0 ] || yes=1

while [ $# -gt 0 ]; do
  case "$1" in
    --yes) yes=1 ;;
    --dir) dir="$2"; asked_dir=1; shift ;;
    --display) display="$2"; shift ;;
    --scale) scale="$2"; shift ;;
    --desktop) desktop=1 ;;
    --uninstall) uninstall=1 ;;
    *) echo "unknown option: $1" >&2; exit 2 ;;
  esac
  shift
done

if [ "$uninstall" = 1 ]; then
  # Only what the install put there: a folder given with --dir may hold other things (the install copies straight into it).
  [ -x "$dir/SandboxShip.x86_64" ] || { echo "No Sandbox Ship in $dir." >&2; exit 1; }
  rm -rf "$dir"/data_Game_*
  rm -f "$dir/SandboxShip.x86_64" "$dir/sandbox-ship.png" "$apps/sandbox-ship.desktop"
  rmdir "$dir" 2>/dev/null || true
  rm -f "$(xdg-user-dir DESKTOP 2>/dev/null || echo "$HOME/Desktop")/sandbox-ship.desktop"
  echo "Sandbox Ship removed. Saves and settings kept in: $user"
  exit 0
fi

test -x "$here/SandboxShip.x86_64" || { echo "Run this from the unpacked archive." >&2; exit 1; }

ask() { # ask VARIABLE "question" default
  [ "$yes" = 1 ] && return
  read -r -p "$2 [$3] " reply || reply=""
  printf -v "$1" '%s' "${reply:-$3}"
}

# 1. Dependencies: the engine and .NET travel in the export; only OpenSSL (online games' encryption) is the system's.
echo "== Dependencies"
if ldconfig -p 2>/dev/null | grep -q 'libssl\.so\.\(3\|1\.1\)'; then
  echo "OpenSSL: present"
else
  echo "OpenSSL 3 (libssl): MISSING. Games over the network need it; install it with your package manager"
  echo "  (Fedora: openssl-libs, Debian/Ubuntu: libssl3, Arch: openssl). The rest of the game runs without."
fi

# 2. Folder, 3. display, 4. shortcut.
echo "== Options"
[ "$asked_dir" = 1 ] || ask dir "Install folder" "$dir"
ask display "Display (windowed, fullscreen, borderless)" "$display"
ask scale "Interface scale (auto, 0.75, 0.9, 1, 1.1, 1.25, 1.5)" "$scale"
[ "$desktop" = 1 ] || { r=n; ask r "Shortcut on the desktop? (y/n)" "n"; [ "$r" = y ] && desktop=1 || true; }

case "$display" in windowed) d=0 ;; fullscreen) d=1 ;; borderless) d=2 ;; *) echo "bad --display: $display" >&2; exit 2 ;; esac
case "$scale" in auto|0.75|0.9|1|1.1|1.25|1.5) ;; *) echo "bad --scale: $scale" >&2; exit 2 ;; esac

# 5. The copy. The data folder of an older version goes first: what the new one lacks goes with it.
case "$dir" in *$'\n'*) echo "bad --dir" >&2; exit 2 ;; esac
echo "== Installing into $dir"
mkdir -p "$dir"
dir="$(realpath "$dir")"
rm -rf "$dir"/data_Game_*
cp -a "$here/SandboxShip.x86_64" "$here"/data_Game_* "$dir/"
[ -f "$here/icon.png" ] && cp "$here/icon.png" "$dir/sandbox-ship.png"

mkdir -p "$apps"
entry="$apps/sandbox-ship.desktop"
path="${dir//\\/\\\\}"
quoted="${path//\\/\\\\}"
quoted="${quoted//\"/\\\\\"}"
quoted="${quoted//\`/\\\\\`}"
quoted="${quoted//\$/\\\\\$}"
quoted="${quoted//%/%%}"
while IFS= read -r line; do
  case "$line" in
    Exec=*) printf 'Exec="%s/SandboxShip.x86_64"\n' "$quoted" ;;
    Icon=*) printf 'Icon=%s/sandbox-ship.png\n' "$path" ;;
    *) printf '%s\n' "$line" ;;
  esac
done < "$here/sandbox-ship.desktop" > "$entry"
if [ "$desktop" = 1 ]; then
  target="$(xdg-user-dir DESKTOP 2>/dev/null || echo "$HOME/Desktop")"
  mkdir -p "$target" && cp "$entry" "$target/" && chmod +x "$target/sandbox-ship.desktop"
fi

if [ ! -e "$user/settings.json" ] && { [ "$d" != 0 ] || [ "$scale" != auto ]; }; then
  mkdir -p "$user"
  if [ "$scale" = auto ]; then printf '{"Display":%s}' "$d" > "$user/settings.json"
  else printf '{"Display":%s,"UiScale":%s,"UiScaleChosen":true}' "$d" "$scale" > "$user/settings.json"; fi
fi
echo "Done. Start it from the applications menu, or: $dir/SandboxShip.x86_64"
