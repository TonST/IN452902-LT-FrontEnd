@echo off
chcp 65001 >nul
title Tat FoodCaoLanh...

echo ==================================================
echo   DANG TAT HE THONG FOODCAOLANH...
echo ==================================================

:: Tat cac tien trinh dang mo cong 5200 va 5173
powershell -NoProfile -Command "foreach ($port in 5200,5173) { Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue | ForEach-Object { Write-Host ('Dung PID ' + $_.OwningProcess + ' tren cong ' + $port); Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue } }"

:: Tat tien trinh FoodCaoLanh.Api neu con sot
taskkill /F /IM FoodCaoLanh.Api.exe >nul 2>&1

:: Dong 2 cua so terminal da mo
taskkill /F /FI "WINDOWTITLE eq FoodCaoLanh - Backend API (5200)*" >nul 2>&1
taskkill /F /FI "WINDOWTITLE eq FoodCaoLanh - Frontend React (5173)*" >nul 2>&1

echo.
echo Da tat thanh cong ca Backend (5200) va Frontend (5173)!
timeout /t 2 /nobreak >nul
exit
