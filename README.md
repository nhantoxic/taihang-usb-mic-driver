# Taihang USB Mic Driver (WinUSB + Auto-Boot Service)

Bộ cài đặt độc lập trên **Windows 10 / 11 (64-bit)** cho module micro USB **AISpeech Taihang** (`03FE:0301` DFU → `5448:1528` SmartIC Audio Device).

- **Không cần cài Python**, không cần `libusb-1.0.dll`, không cần bật Test Signing.
- Đã nhúng sẵn firmware `TH13_WAKEUP_ZHUIMI_SWEEP_CHINESE_V2.0.07_202401232151.fw` (`1.55 MB`) bên trong `TaihangMicService.exe`.
- Khi cắm module mic qua USB, Windows Service chạy ngầm sẽ tự động:
  1. Bắt thiết bị DFU `VID_03FE&PID_0301` và nạp firmware lên RAM (~5.5 giây).
  2. Chờ `SmartIC Audio Device` (`VID_5448&PID_1528`) lên và đặt **`workMode=1`** (mức thu lớn, rõ trên Windows thay vì `mode=0` mặc định bị nhỏ).
  3. Nâng âm lượng Windows CoreAudio lên **`+20.0 dB`** (~93%) nếu đang dưới `10.0 dB` (như mức mặc định `+7.62 dB`) và bỏ mute.

---

## 1. Cách cài đặt cho người nhận (chạy 1 lần duy nhất)

1. Vào mục **[Releases](../../releases/latest)** tải file **`TaihangUsbMicDriver-v1.0.0-win64.zip`** *(khuyên dùng — đã có sẵn file chạy & driver đầy đủ)* hoặc clone repo.
2. **Giải nén toàn bộ** thư mục ZIP ra máy (không chạy trực tiếp từ bên trong file `.zip`).
3. Bấm đúp chuột vào **`install.bat`** → chọn **Yes** khi cửa sổ **UAC (Administrator)** hiện lên.
4. Cắm module USB mic vào máy tính và đợi **~6–7 giây** → Windows sẽ tự nhận **`Microphone Array (SmartIC Audio Device)`** sẵn sàng thu âm.

> **Lưu ý về cấu tạo kênh:** Bo mạch dùng firmware 8 kênh (`16 kHz, 16-bit`), nhưng trên giao diện âm thanh chuẩn Windows hiển thị 2 kênh (`CH0 = CH1`).

---

## 2. Kiểm tra trạng thái & tinh chỉnh nhanh (CLI)

Mở Command Prompt hoặc PowerShell và chạy:

```bat
"C:\Program Files\TaihangUsbMic\TaihangMicService.exe" --status
```

Các tùy chọn khác:
- `--boot` — Nạp lại firmware thủ công và áp `workMode=1`
- `--set-mode <0|1|2>` — Đổi chế độ `workMode` của chip
- `--set-vol <dB>` — Đặt mức khuếch đại CoreAudio theo dB (ví dụ `20.0`)
- `--watch` — Chạy theo dõi trực tiếp trong cửa sổ console (`Ctrl+C` để dừng)

---

## 3. Nhật ký hoạt động & Gỡ cài đặt

- **File log của Windows Service:** `%ProgramData%\TaihangUsbMic\service.log`
- **Gỡ cài đặt:** Bấm đúp chuột vào **`uninstall.bat`** và chọn **Yes** ở cửa sổ UAC (dừng và xóa service `TaihangUsbMicService` cùng thư mục cài đặt).

---

## 4. Cấu trúc thư mục

- `TaihangMicService.exe` — Chương trình chính + firmware nhúng + Windows Service (`x64`)
- `install.bat` / `uninstall.bat` — Bộ cài / gỡ cài đặt 1-click (UAC)
- `drivers\dfu_03fe_0301\` — Gói WinUSB driver (`VID_03FE&PID_0301`) kèm `amd64\` coinstaller DLL
- `drivers\ctrl_5448_1528_mi02\` — Gói WinUSB driver (`VID_5448&PID_1528&MI_02`) kèm `amd64\` coinstaller DLL
- `certs\` — 2 chứng chỉ công khai (`.cer`) để cài WinUSB trên máy Windows sạch
- `src\TaihangMicService.cs` & `build.bat` — Mã nguồn C# và script tự biên dịch bằng `csc.exe` (`.NET Framework 4.x`)
