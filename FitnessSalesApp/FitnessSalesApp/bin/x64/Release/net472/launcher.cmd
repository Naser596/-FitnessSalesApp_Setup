@echo off
REM Launcher wrapper for Windows 7/10/11 compatibility
REM Uses cmd.exe instead of command.com
cd /d "%~dp0"
cmd.exe /c install.bat
