@echo off
rem Membangun ulang FarmGuard setelah dimodifikasi:
rem   1. FarmGuard/Build Everything  (scene + prefab dari Assets/FarmGuard/Editor/FarmGuardBuilder.cs)
rem   2. Build Windows               (Builds\Windows\FarmGuard.exe)
rem Tutup Unity Editor yang membuka proyek ini dulu; Unity tidak bisa membuka proyek yang sama dua kali.
setlocal
set "UNITY=D:\Unity\6000.3.25f1\Editor\Unity.exe"
set "PROJECT=%~dp0"
set "PROJECT=%PROJECT:~0,-1%"

if not exist "%UNITY%" (
  echo Unity 6000.3.25f1 tidak ditemukan di %UNITY%
  pause
  exit /b 1
)
tasklist /FI "IMAGENAME eq FarmGuard.exe" | find /I "FarmGuard.exe" >nul && (
  echo FarmGuard.exe masih berjalan. Tutup game dulu, lalu jalankan skrip ini lagi.
  pause
  exit /b 1
)

echo [1/2] Membangun scene dan prefab...
"%UNITY%" -batchmode -nographics -quit -projectPath "%PROJECT%" -executeMethod FarmGuard.EditorTools.FarmGuardBuilder.BuildAll -logFile "%PROJECT%\Logs\build_all.log"
if errorlevel 1 goto gagal

echo [2/2] Membangun FarmGuard.exe...
"%UNITY%" -batchmode -nographics -quit -projectPath "%PROJECT%" -buildTarget Win64 -executeMethod FarmGuard.EditorTools.FarmGuardBuilder.BuildWindows -logFile "%PROJECT%\Logs\build_windows.log"
if errorlevel 1 goto gagal

echo.
echo Selesai. Game terbaru: %PROJECT%\Builds\Windows\FarmGuard.exe
pause
exit /b 0

:gagal
echo.
echo Build GAGAL. Kalau Unity Editor sedang membuka proyek ini, tutup dulu lalu coba lagi.
echo Detail ada di %PROJECT%\Logs\build_all.log dan build_windows.log
pause
exit /b 1
