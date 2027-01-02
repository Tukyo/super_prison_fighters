@echo off
rem Finds everything new, and opens the hub in the browser
cd /d "%~dp0.."
python Tools\Hub\hub.py
if errorlevel 1 pause
