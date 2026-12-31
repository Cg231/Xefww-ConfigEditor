@echo off
setlocal
title Xefww ConfigEditor Setup (GitHub)
cd /d "%~dp0"
echo.
echo  ==============================================
echo    Xefww ConfigEditor - GitHub Setup Wizard
echo  ==============================================
echo.
powershell -NoProfile -ExecutionPolicy Bypass -Sta -File "%~dp0Install.ps1"
if errorlevel 1 (
  echo.
  echo Setup did not complete. Try right-click Install.ps1 ^> Properties ^> Unblock, then run Setup.bat again.
  pause
)
endlocal
