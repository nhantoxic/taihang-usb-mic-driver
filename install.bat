@echo off
setlocal EnableExtensions
title Cai dat Taihang USB Mic Driver + Service

net session >nul 2>&1
if errorlevel 1 (
    echo Dang yeu cau quyen Administrator ^(UAC^)...
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath 'cmd.exe' -ArgumentList '/c','""%~f0""' -Verb RunAs"
    exit /b 0
)

set "PKG_DIR=%~dp0"
set "INSTALL_DIR=C:\Program Files\TaihangUsbMic"
set "SVC_NAME=TaihangUsbMicService"
set "EXE_PATH=%INSTALL_DIR%\TaihangMicService.exe"

echo ========================================================
echo   CAI DAT TAIHANG USB MIC DRIVER (WinUSB + Service)
echo ========================================================
echo.

echo [1/5] Nap chung chi WinUSB ^(Root ^& TrustedPublisher^)...
certutil -addstore -f Root "%PKG_DIR%certs\dfu_03fe_0301.cer" >nul
certutil -addstore -f TrustedPublisher "%PKG_DIR%certs\dfu_03fe_0301.cer" >nul
certutil -addstore -f Root "%PKG_DIR%certs\ctrl_5448_1528_mi02.cer" >nul
certutil -addstore -f TrustedPublisher "%PKG_DIR%certs\ctrl_5448_1528_mi02.cer" >nul
echo   - Da nap xong 2 chung chi.

echo [2/5] Cai goi WinUSB driver ^(03FE:0301 va 5448:1528 MI_02^)...
for %%F in ("%PKG_DIR%drivers\dfu_03fe_0301\*.inf") do (
    pnputil /add-driver "%%~fF" /install
    if errorlevel 1 if not "%errorlevel%"=="259" if not "%errorlevel%"=="3010" (
        echo   [CANH BAO] pnputil dfu tra ve ma %errorlevel%
    )
)
for %%F in ("%PKG_DIR%drivers\ctrl_5448_1528_mi02\*.inf") do (
    pnputil /add-driver "%%~fF" /install
    if errorlevel 1 if not "%errorlevel%"=="259" if not "%errorlevel%"=="3010" (
        echo   [CANH BAO] pnputil ctrl tra ve ma %errorlevel%
    )
)

echo [3/5] Chep TaihangMicService.exe vao "%INSTALL_DIR%"...
sc query "%SVC_NAME%" >nul 2>&1
if not errorlevel 1 (
    echo   - Dung va xoa service cu...
    sc stop "%SVC_NAME%" >nul 2>&1
    timeout /t 2 /nobreak >nul
    sc delete "%SVC_NAME%" >nul 2>&1
    timeout /t 2 /nobreak >nul
)
if not exist "%INSTALL_DIR%" mkdir "%INSTALL_DIR%"
copy /y "%PKG_DIR%TaihangMicService.exe" "%EXE_PATH%" >nul
if errorlevel 1 (
    echo [LOI] Khong chep duoc "%EXE_PATH%".
    pause
    exit /b 1
)

echo [4/5] Dang ky va khoi chay Windows Service "%SVC_NAME%"...
sc create "%SVC_NAME%" binPath= "\"%EXE_PATH%\" --service" start= auto DisplayName= "Taihang USB Mic Auto-Boot Service"
if errorlevel 1 (
    echo [LOI] Khong tao duoc Windows Service.
    pause
    exit /b 1
)
sc description "%SVC_NAME%" "Tu dong nap firmware RAM va cau hinh workMode=1 cho module mic USB AISpeech Taihang (03FE:0301 -> 5448:1528)." >nul
sc failure "%SVC_NAME%" reset= 86400 actions= restart/5000/restart/5000/restart/5000 >nul
sc start "%SVC_NAME%"
timeout /t 2 /nobreak >nul

echo.
echo [5/5] Trang thai sau cai dat:
sc query "%SVC_NAME%"
echo.
"%EXE_PATH%" --status
echo.
echo ========================================================
echo   HOAN TAT! Tu nay cam USB mic la Windows tu nhan.
echo ========================================================
pause
