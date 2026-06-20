@echo off
setlocal
cd /d "%~dp0"

set "APP=dist\winui\ArcShelf.WinUI.exe"
if exist "%APP%" (
  start "" "%APP%"
  goto :eof
)

echo Arc Shelf WinUI has not been published yet.
echo Run:
echo powershell -ExecutionPolicy Bypass -File scripts\publish-winui.ps1
pause
