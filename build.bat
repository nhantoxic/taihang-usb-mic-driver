@echo off
setlocal
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "FW=%~1"
if "%FW%"=="" set "FW=%~dp0firmware.fw"
if not exist "%CSC%" (
    echo [LOI] Khong tim thay %CSC%
    exit /b 1
)
if not exist "%FW%" (
    echo [LOI] Khong tim thay firmware: %FW%
    echo Cach dung: build.bat ^<duong-dan-toi-file-firmware.fw^>
    exit /b 1
)
"%CSC%" /nologo /target:exe /platform:x64 /optimize+ /r:System.ServiceProcess.dll /resource:"%FW%",firmware.fw /out:"%~dp0TaihangMicService.exe" "%~dp0src\TaihangMicService.cs"
if errorlevel 1 exit /b 1
echo Da bien dich xong: "%~dp0TaihangMicService.exe"
