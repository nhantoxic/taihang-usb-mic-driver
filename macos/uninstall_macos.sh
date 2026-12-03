#!/bin/bash
set -euo pipefail

APP_DIR="$HOME/Library/Application Support/TaihangUsbMic"
PLIST_PATH="$HOME/Library/LaunchAgents/com.taihang.usbmic.plist"
LOG_PATH="$HOME/Library/Logs/TaihangUsbMic.log"
LABEL="com.taihang.usbmic"
UID_NUM="$(id -u)"

echo "========================================================"
echo "  GO CAI DAT TAIHANG USB MIC CHO macOS"
echo "========================================================"
echo

echo "[1/3] Dang dung va go LaunchAgent ($LABEL)..."
launchctl bootout "gui/$UID_NUM/$LABEL" >/dev/null 2>&1 || launchctl unload "$PLIST_PATH" >/dev/null 2>&1 || true
rm -f "$PLIST_PATH"

echo "[2/3] Dang xoa thu muc ung dung \"$APP_DIR\"..."
rm -rf "$APP_DIR"

echo "[3/3] Dang xoa file log \"$LOG_PATH\"..."
rm -f "$LOG_PATH" "$LOG_PATH.bak"

echo
echo "Da go cai dat hoan tat."
