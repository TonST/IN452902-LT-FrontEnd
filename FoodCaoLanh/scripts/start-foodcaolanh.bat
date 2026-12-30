@echo off
chcp 65001 >nul
title Khoi dong FoodCaoLanh...

echo ==================================================
echo   KHOI DONG HE THONG FOODCAOLANH (Full-Stack)
echo   Backend : http://localhost:5200/swagger
echo   Frontend: http://localhost:5173/#/overview
echo ==================================================

:: Don cong cu neu dang chay truoc do
powershell -NoProfile -Command "foreach ($port in 5200,5173) { Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue | ForEach-Object { Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue } }" >nul 2>&1

echo [1/3] Dang bat Backend (.NET 8 Minimal API - cong 5200)...
if exist "D:\001.AI\gg_PTHDT\FoodCaoLanh\backend\FoodCaoLanh.Api\bin\Debug\net8.0\FoodCaoLanh.Api.dll" (
    start "FoodCaoLanh - Backend API (5200)" /D "D:\001.AI\gg_PTHDT\FoodCaoLanh\backend" cmd /k "dotnet run --no-build --project FoodCaoLanh.Api --launch-profile http"
) else (
    start "FoodCaoLanh - Backend API (5200)" /D "D:\001.AI\gg_PTHDT\FoodCaoLanh\backend" cmd /k "dotnet run --project FoodCaoLanh.Api --launch-profile http"
)

echo [2/3] Dang bat Frontend (React 18 + Vite - cong 5173)...
start "FoodCaoLanh - Frontend React (5173)" /D "D:\001.AI\gg_PTHDT\FoodCaoLanh\frontend" cmd /k "npm run dev"

echo [3/3] Dang cho server san sang (4 giay)...
timeout /t 4 /nobreak >nul

echo Mo trinh duyet tai http://localhost:5173/#/overview ...
start "" "http://localhost:5173/#/overview"
echo Hoan tat! Cua so nay se tu dong dong sau 2 giay.
timeout /t 2 /nobreak >nul
exit
