#!/bin/bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
APP_DIR="$HOME/Library/Application Support/TaihangUsbMic"
VENV_DIR="$APP_DIR/venv"
PLIST_DIR="$HOME/Library/LaunchAgents"
PLIST_PATH="$PLIST_DIR/com.taihang.usbmic.plist"
LOG_PATH="$HOME/Library/Logs/TaihangUsbMic.log"
LABEL="com.taihang.usbmic"

echo "========================================================"
echo "  CAI DAT TAIHANG USB MIC CHO macOS (LaunchAgent)"
echo "========================================================"
echo

if ! command -v python3 >/dev/null 2>&1; then
    echo "[LOI] Khong tim thay python3. Hay cai Python 3 hoac Homebrew (brew install python)."
    exit 1
fi

find_libusb() {
    for p in /opt/homebrew/lib/libusb-1.0.dylib /usr/local/lib/libusb-1.0.dylib /opt/local/lib/libusb-1.0.dylib; do
        if [ -f "$p" ]; then
            echo "$p"
            return 0
        fi
    done
    return 1
}

echo "[1/5] Kiem tra libusb..."
if LIBUSB_PATH="$(find_libusb)"; then
    echo "  - Da co libusb: $LIBUSB_PATH"
else
    BREW_BIN=""
    if command -v brew >/dev/null 2>&1; then
        BREW_BIN="$(command -v brew)"
    elif [ -x /opt/homebrew/bin/brew ]; then
        BREW_BIN="/opt/homebrew/bin/brew"
    elif [ -x /usr/local/bin/brew ]; then
        BREW_BIN="/usr/local/bin/brew"
    fi

    if [ -n "$BREW_BIN" ]; then
        echo "  - Chua co libusb -> dang cai bang Homebrew ($BREW_BIN install libusb)..."
        "$BREW_BIN" install libusb
    else
        echo "[LOI] Chua co libusb va chua co Homebrew."
        echo "Hay cai Homebrew tai https://brew.sh roi chay:"
        echo "  brew install libusb"
        echo "Sau do chay lai: bash \"$0\""
        exit 1
    fi
fi

echo "[2/5] Chep ma nguon & firmware vao \"$APP_DIR\"..."
mkdir -p "$APP_DIR" "$PLIST_DIR" "$HOME/Library/Logs"
cp -f "$SCRIPT_DIR/taihang_mic.py" "$APP_DIR/taihang_mic.py"
cp -f "$SCRIPT_DIR/firmware.fw" "$APP_DIR/firmware.fw"
chmod +x "$APP_DIR/taihang_mic.py"

echo "[3/5] Tao Python venv va cai pyusb..."
if [ ! -x "$VENV_DIR/bin/python" ]; then
    python3 -m venv "$VENV_DIR"
fi
"$VENV_DIR/bin/pip" install --quiet --upgrade pyusb

cat > "$APP_DIR/taihang-mic" << 'EOF'
#!/bin/bash
APP_DIR="$HOME/Library/Application Support/TaihangUsbMic"
exec "$APP_DIR/venv/bin/python" "$APP_DIR/taihang_mic.py" "$@"
EOF
chmod +x "$APP_DIR/taihang-mic"

echo "[4/5] Dang ky va khoi chay LaunchAgent ($LABEL)..."
cat > "$PLIST_PATH" << EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>Label</key>
    <string>$LABEL</string>
    <key>ProgramArguments</key>
    <array>
        <string>$VENV_DIR/bin/python</string>
        <string>$APP_DIR/taihang_mic.py</string>
        <string>--watch</string>
        <string>--work-mode</string>
        <string>1</string>
        <string>--log</string>
        <string>$LOG_PATH</string>
    </array>
    <key>RunAtLoad</key>
    <true/>
    <key>KeepAlive</key>
    <true/>
    <key>StandardOutPath</key>
    <string>$LOG_PATH</string>
    <key>StandardErrorPath</key>
    <string>$LOG_PATH</string>
</dict>
</plist>
EOF

UID_NUM="$(id -u)"
launchctl bootout "gui/$UID_NUM/$LABEL" >/dev/null 2>&1 || launchctl unload "$PLIST_PATH" >/dev/null 2>&1 || true
if ! launchctl bootstrap "gui/$UID_NUM" "$PLIST_PATH" >/dev/null 2>&1; then
    launchctl load -w "$PLIST_PATH"
fi

echo "[5/5] Kiem tra trang thai hien tai:"
"$APP_DIR/taihang-mic" --status || true

echo
echo "========================================================"
echo "  HOAN TAT!"
echo "  - Tu nay cam USB mic la macOS tu nap firmware + dat mode=1."
echo "  - Trong System Settings -> Sound -> Input chon 'SmartIC Audio Device'"
echo "    va keo Input volume len khoang 85-95%."
echo "  - Xem log chay ngam: tail -f \"$LOG_PATH\""
echo "  - Kiem tra nhanh  : \"$APP_DIR/taihang-mic\" --status"
echo "========================================================"
