====================================================================
  TAIHANG USB MIC DRIVER PACKAGE (WinUSB + Windows Service)
  Cho module mic USB AISpeech Taihang (03FE:0301 -> 5448:1528)
====================================================================

1. THANH PHAN GOI
- TaihangMicService.exe : Chuong trinh C# (.NET Framework 4.x x64) doc lap,
                          KHONG can Python, KHONG can libusb-1.0.dll.
                          Da nhung san firmware:
                          TH13_WAKEUP_ZHUIMI_SWEEP_CHINESE_V2.0.07_202401232151.fw (1.55 MB).
- drivers\              : 2 goi WinUSB driver chinh thuc xuat tu DriverStore
                          cho VID_03FE&PID_0301 (DFU) va VID_5448&PID_1528&MI_02 (vdcmd),
                          dung truc tiep WinUSB.sys co san cua Windows 10/11.
- certs\                : 2 chung chi cong khai (.cer) tuong ung de cai tren
                          may Windows khac ma khong can bat Test Signing.
- install.bat           : Cai dat 1-click (quyen Admin): nap cert + cai WinUSB
                          + dang ky va chay ngam TaihangUsbMicService.
- uninstall.bat         : Dung, xoa service va don thu muc cai dat.
- src\ + build.bat      : Ma nguon C# va script bien dich lai bang csc.exe.

2. CACH CAI DAT
- Bam dup chuot vao `install.bat` -> chon Yes khi cua so UAC hien len.
- Tu lan sau, moi khi cam module USB (hoac khoi dong lai Windows), service se
  tu dong bat su kien 03FE:0301, nap firmware (~5s), doi sang 5448:1528,
  dat `workMode=1` va nang Windows CoreAudio len +20.0 dB (neu dang < 10 dB).

3. CAC LENH KIEM TRA NHANH (CLI)
Mo Command Prompt / PowerShell va chay:
  "C:\Program Files\TaihangUsbMic\TaihangMicService.exe" --status
  "C:\Program Files\TaihangUsbMic\TaihangMicService.exe" --boot
  "C:\Program Files\TaihangUsbMic\TaihangMicService.exe" --set-mode 1
  "C:\Program Files\TaihangUsbMic\TaihangMicService.exe" --set-vol 20.0
  "C:\Program Files\TaihangUsbMic\TaihangMicService.exe" --watch

4. NHAT KY HOAT DONG (LOG)
- File log cua Windows Service nam tai:
  %ProgramData%\TaihangUsbMic\service.log

5. GO CAI DAT
- Bam dup chuot vao `uninstall.bat` (chay voi quyen Admin).
