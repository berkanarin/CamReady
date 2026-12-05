@echo off
setlocal
cd /d "%~dp0"
if not exist "%~dp0app\bin\CamReady.exe" (
 echo CamReady dosyalari bulunamadi: app\bin\CamReady.exe
 echo app klasorunu bu BAT dosyasi ile ayni klasorde tutun.
 pause
 exit /b 1
)
start "" "%~dp0app\bin\CamReady.exe" %*
exit /b 0
