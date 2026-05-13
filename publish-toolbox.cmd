@echo off
setlocal
pwsh -NoProfile -ExecutionPolicy Bypass -File "%~dp0publish-toolbox.ps1" %*
endlocal
