@echo off
rem D:\wecom-py\run_daily.bat
cd /d D:\wecom-py
set PYTHONUTF8=1
python daily_notice.py >> send.log 2>&1
