@echo off
rem Double-click this file to run the read-only Microsoft 365 install check.
rem Do NOT "Run as administrator". Add -CheckLicense to also check the license.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Check-M365Install.ps1" %*
echo.
pause
