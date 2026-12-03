#!/bin/bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
APP_CLI="$HOME/Library/Application Support/TaihangUsbMic/taihang-mic"

echo "========================================================"
echo "  KICH HOAT NHANH TAIHANG USB MIC (CHAY 1 LAN)"
echo "========================================================"
echo

run_cmd() {
    if [ -x "$APP_CLI" ]; then
        "$APP_CLI" "$@"
        return $?
    fi

    local has_libusb=0
    for p in /opt/homebrew/lib/libusb-1.0.dylib /usr/local/lib/libusb-1.0.dylib /opt/local/lib/libusb-1.0.dylib; do
        if [ -f "$p" ]; then
            has_libusb=1
            break
        fi
    done

    if [ "$has_libusb" -eq 0 ]; then
        local brew_bin=""
        if command -v brew >/dev/null 2>&1; then
            brew_bin="$(command -v brew)"
        elif [ -x /opt/homebrew/bin/brew ]; then
            brew_bin="/opt/homebrew/bin/brew"
        elif [ -x /usr/local/bin/brew ]; then
            brew_bin="/usr/local/bin/brew"
        fi
        if [ -n "$brew_bin" ]; then
            echo "Dang cai libusb qua Homebrew..."
            "$brew_bin" install libusb
        else
            echo "[LOI] Chua co libusb. Hay cai Homebrew (https://brew.sh) roi chay: brew install libusb"
            return 1
        fi
    fi

    local tmp_venv="/tmp/taihang_mic_venv"
    if [ ! -x "$tmp_venv/bin/python" ]; then
        echo "Dang tao venv tam tai $tmp_venv va cai pyusb..."
        python3 -m venv "$tmp_venv"
        "$tmp_venv/bin/pip" install --quiet --upgrade pyusb
    fi
    "$tmp_venv/bin/python" "$SCRIPT_DIR/taihang_mic.py" --fw "$SCRIPT_DIR/firmware.fw" "$@"
}

STATUS_OUT="$(run_cmd --status || true)"
printf "%s\n" "$STATUS_OUT"

if printf "%s\n" "$STATUS_OUT" | grep -q "DFU  (03FE:0301): present=True"; then
    echo
    echo "Thay DFU (03FE:0301) -> dang nap firmware va dat workMode=1..."
    run_cmd --boot --work-mode 1
elif printf "%s\n" "$STATUS_OUT" | grep -q "Audio(5448:1528): present=True"; then
    echo
    echo "Thay Audio (5448:1528) -> dang dat workMode=1..."
    run_cmd --set-mode 1
else
    echo
    echo "[CHUA THAY THIET BI] Hay cam module USB mic Taihang vao may Mac roi chay lai."
fi

echo
read -r -p "Nhan Enter de dong cua so..." _
