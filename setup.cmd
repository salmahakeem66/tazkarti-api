@echo off
rem Runs setup.ps1 even when PowerShell script execution is blocked on this PC.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0setup.ps1" %*
if errorlevel 1 (
  echo.
  echo Setup failed. See the error above.
  exit /b 1
)
