@echo off
rem MySQL8.4新手教程\code\ch46\backup.bat
setlocal
set "MYSQLDUMP=C:\Program Files\MySQL\MySQL Server 8.4\bin\mysqldump.exe"
set "BACKUP_DIR=D:\mysql-backup"
set "DATABASE=shop"
if not exist "%BACKUP_DIR%" mkdir "%BACKUP_DIR%"
for /f %%i in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd_HHmmss"') do set "NOW=%%i"
set "FINAL=%BACKUP_DIR%\%DATABASE%_%NOW%.sql"
set "TEMP=%FINAL%.tmp"
set "LOG=%BACKUP_DIR%\backup.log"
"%MYSQLDUMP%" --login-path=backup --single-transaction --routines --triggers --events --no-tablespaces --databases %DATABASE% --result-file="%TEMP%" 2>>"%LOG%"
if errorlevel 1 goto failed
findstr /c:"-- Dump completed on " "%TEMP%" >nul || goto failed
move /y "%TEMP%" "%FINAL%" >nul
forfiles /p "%BACKUP_DIR%" /m "%DATABASE%_*.sql" /d -7 /c "cmd /c del @path" 2>nul
for %%F in ("%FINAL%") do echo %date% %time% OK %%~fF %%~zF bytes>>"%LOG%"
exit /b 0
:failed
set "CODE=%errorlevel%"
del "%TEMP%" 2>nul
echo %date% %time% FAIL exit=%CODE% database=%DATABASE%>>"%LOG%"
exit /b %CODE%
