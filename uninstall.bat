@echo off
setlocal EnableExtensions
title Go cai dat Taihang USB Mic Service

net session >nul 2>&1
if errorlevel 1 (
    echo Dang yeu cau quyen Administrator ^(UAC^)...
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath 'cmd.exe' -ArgumentList '/c','""%~f0""' -Verb RunAs"
    exit /b 0
)

set "SVC_NAME=TaihangUsbMicService"
set "INSTALL_DIR=C:\Program Files\TaihangUsbMic"
set "LOG_DIR=%ProgramData%\TaihangUsbMic"

echo ========================================================
echo   GO CAI DAT TAIHANG USB MIC SERVICE
echo ========================================================
echo.

sc query "%SVC_NAME%" >nul 2>&1
if not errorlevel 1 (
    echo [1/3] Dang dung va xoa service "%SVC_NAME%"...
    sc stop "%SVC_NAME%" >nul 2>&1
    timeout /t 2 /nobreak >nul
    sc delete "%SVC_NAME%"
    timeout /t 2 /nobreak >nul
) else (
    echo [1/3] Service "%SVC_NAME%" khong ton tai.
)

echo [2/3] Dang xoa thu muc cai dat "%INSTALL_DIR%"...
if exist "%INSTALL_DIR%" rmdir /s /q "%INSTALL_DIR%"

echo [3/3] Dang xoa log "%LOG_DIR%"...
if exist "%LOG_DIR%" rmdir /s /q "%LOG_DIR%"

echo.
echo Da go cai dat hoan tat. ^(2 goi WinUSB driver van duoc giu trong DriverStore^)
pause
