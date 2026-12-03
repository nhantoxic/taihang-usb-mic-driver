====================================================================
  TAIHANG USB MIC CHO macOS (Apple Silicon M1-M4 & Intel)
  Module mic USB AISpeech Taihang (03FE:0301 -> 5448:1528)
====================================================================

Yeu cau:
- macOS 12+ (Apple Silicon hoac Intel)
- Python 3 + libusb (script se tu cai libusb qua Homebrew neu co san brew)

1. CAI DAT CHAY NGAM TU DONG (KHUYEN DUNG - KHONG CAN SUDO)
Mo Terminal trong thu muc nay va chay:
  bash install_macos.sh

Sau khi cai:
- LaunchAgent `com.taihang.usbmic` tu dong chay ngam moi khi dang nhap.
- Moi khi cam USB mic, script tu nap firmware DFU (~5.5s) va dat `workMode=1`.
- Vao System Settings -> Sound -> Input, chon "SmartIC Audio Device"
  va chinh Input volume len khoang 85-95% (tranh de 100% neu noi gan).

2. CHAY THU 1 LAN KHONG CAN CAI LAUNCHAGENT
- Bam chuot phai vao `run_once.command` -> Open (lan dau neu macOS hoi Gatekeeper).
  Hoac chay Terminal:
  bash run_once.command

3. KIEM TRA & QUAN LY
- Kiem tra trang thai:
  "$HOME/Library/Application Support/TaihangUsbMic/taihang-mic" --status
- Xem log nen:
  tail -f ~/Library/Logs/TaihangUsbMic.log
- Go cai dat:
  bash uninstall_macos.sh
