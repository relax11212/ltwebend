@echo off
title Fruitkha Web Server - IIS Express
echo ========================================================
echo        KHOI DONG WEBSITE FRUITKHA TREN VS CODE
echo ========================================================
cd /d "%~dp0"

echo [1/3] Dang kiem tra va bien dich ma nguon...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if %ERRORLEVEL% NEQ 0 (
    echo [LOI] Bien dich that bai! Vui long kiem tra code.
    pause
    exit /b %ERRORLEVEL%
)

echo [2/3] Dang mo trinh duyet den http://localhost:5000 ...
start http://localhost:5000

echo [3/3] Dang khoi chay IIS Express tai cong 5000...
echo Nhan Ctrl + C de dung server.
echo ========================================================
"C:\Program Files\IIS Express\iisexpress.exe" /path:"%~dp0." /port:5000
pause