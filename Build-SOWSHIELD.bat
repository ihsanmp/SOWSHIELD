@echo off
rem Membangun ulang SOWSHIELD setelah dimodifikasi:
rem   1. SOWSHIELD/Build Everything  (scene + prefab dari Assets/SOWSHIELD/Editor/SOWSHIELDBuilder.cs)
rem   2. Build Windows               (Builds\Windows\SOWSHIELD.exe)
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
tasklist /FI "IMAGENAME eq SOWSHIELD.exe" | find /I "SOWSHIELD.exe" >nul && (
  echo SOWSHIELD.exe masih berjalan. Tutup game dulu, lalu jalankan skrip ini lagi.
  pause
  exit /b 1
)

echo [1/2] Membangun scene dan prefab...
"%UNITY%" -batchmode -nographics -quit -projectPath "%PROJECT%" -executeMethod SowShield.EditorTools.SowShieldBuilder.BuildAll -logFile "%PROJECT%\Logs\build_all.log"
if errorlevel 1 goto gagal

echo [2/2] Membangun SOWSHIELD.exe...
"%UNITY%" -batchmode -nographics -quit -projectPath "%PROJECT%" -buildTarget Win64 -executeMethod SowShield.EditorTools.SowShieldBuilder.BuildWindows -logFile "%PROJECT%\Logs\build_windows.log"
if errorlevel 1 goto gagal

echo.
echo Selesai. Game terbaru: %PROJECT%\Builds\Windows\SOWSHIELD.exe
pause
exit /b 0

:gagal
echo.
echo Build GAGAL. Kalau Unity Editor sedang membuka proyek ini, tutup dulu lalu coba lagi.
echo Detail ada di %PROJECT%\Logs\build_all.log dan build_windows.log
pause
exit /b 1
