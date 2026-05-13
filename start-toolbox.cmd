@echo off
setlocal
pwsh -NoProfile -ExecutionPolicy Bypass -File "%~dp0start-toolbox.ps1" %*
endlocal
