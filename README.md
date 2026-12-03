# Taihang USB Mic Driver (Windows & macOS)

Bộ công cụ & dịch vụ chạy ngầm cho module micro USB **AISpeech Taihang** (`03FE:0301` DFU → `5448:1528` SmartIC Audio Device), **cắm là tự nạp firmware lên RAM và bật `workMode=1`** để thu tiếng to, rõ.

- Đã đóng gói sẵn firmware `TH13_WAKEUP_ZHUIMI_SWEEP_CHINESE_V2.0.07_202401232151.fw` (`1.55 MB`).
- Hỗ trợ cả **Windows 10/11 (64-bit)** và **macOS (Apple Silicon M1–M4 & Intel)**.

---

## Phần A — Windows 10 / 11 (64-bit)

- **Không cần cài Python**, không cần `libusb-1.0.dll`, không cần bật Test Signing.
- `TaihangMicService.exe` chạy ngầm dạng **Windows Service**, tự bắt sự kiện `03FE:0301`, nạp DFU (~5.5s), đặt `workMode=1` và nâng Windows CoreAudio lên **`+20.0 dB`** (~93%) nếu đang `< 10 dB`.

### Cách cài đặt trên Windows
1. Tải **`TaihangUsbMicDriver-v1.0.0-win64.zip`** ở mục **[Releases](../../releases)** rồi **giải nén toàn bộ** ra thư mục (không chạy bên trong file `.zip`).
2. Bấm đúp **`install.bat`** → chọn **Yes** ở cửa sổ **UAC (Administrator)**.
3. Cắm USB mic vào máy và đợi **~6–7 giây** → Windows sẽ hiện **`Microphone Array (SmartIC Audio Device)`**.

### Kiểm tra nhanh & gỡ cài đặt (Windows)
```bat
"C:\Program Files\TaihangUsbMic\TaihangMicService.exe" --status
```
- `--boot`, `--set-mode <0|1|2>`, `--set-vol <dB>`, `--watch`
- Log service: `%ProgramData%\TaihangUsbMic\service.log`
- Gỡ bỏ: bấm đúp **`uninstall.bat`** (Yes UAC).

---

## Phần B — macOS (Apple Silicon & Intel, macOS 12+)

- Sử dụng **AppleUSBAudio** có sẵn của macOS cho phần âm thanh (`MI_00`) + `libusb` (`MI_02`) cho DFU và `vdcmd` (**không gọi `set_configuration()`** khi chạy runtime để không làm gián đoạn audio).
- Cài đặt dạng **LaunchAgent** người dùng (không cần `sudo`), tự tạo Python `venv` riêng nên không đụng lỗi PEP 668 của Homebrew Python.

### Cách cài đặt trên macOS
1. Tải **`TaihangUsbMicDriver-v1.1.0-macos.zip`** ở mục **[Releases](../../releases)** và giải nén (hoặc dùng thư mục `macos/` trong repo).
2. Mở Terminal trong thư mục vừa giải nén và chạy **1 lệnh duy nhất**:
   ```bash
   bash install_macos.sh
   ```
   *(Script tự kiểm tra `libusb`, tự cài `brew install libusb` nếu cần, tạo venv cài `pyusb` và nạp LaunchAgent `com.taihang.usbmic`.)*
3. Cắm USB mic và đợi **~6–7 giây**, sau đó vào **System Settings → Sound → Input**, chọn **`SmartIC Audio Device`** và chỉnh thanh Input volume khoảng **85–95%**.

### Chạy thử 1 lần / Kiểm tra / Gỡ bỏ (macOS)
- Chạy thử 1 lần không cần cài LaunchAgent:
  ```bash
  bash run_once.command
  ```
- Kiểm tra trạng thái:
  ```bash
  "$HOME/Library/Application Support/TaihangUsbMic/taihang-mic" --status
  ```
- Xem log chạy ngầm: `tail -f ~/Library/Logs/TaihangUsbMic.log`
- Gỡ cài đặt: `bash uninstall_macos.sh`

---

> **Lưu ý về số kênh:** Bo mạch dùng firmware 8 kênh (`16 kHz, 16-bit`), nhưng trên giao diện âm thanh mặc định của Windows/macOS hiển thị 2 kênh (`CH0 = CH1`).

---

## Cấu trúc thư mục

- **Windows:** `TaihangMicService.exe`, `install.bat`, `uninstall.bat`, `drivers\`, `certs\`, `src\TaihangMicService.cs`, `build.bat`
- **macOS:** `macos\taihang_mic.py`, `macos\firmware.fw`, `macos\install_macos.sh`, `macos\uninstall_macos.sh`, `macos\run_once.command`, `macos\README_MACOS.txt`
