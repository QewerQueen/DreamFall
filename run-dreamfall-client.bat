@echo off
cd /d "%~dp0"
dotnet run --project Content.Client -- --connect --connect-address 127.0.0.1:1212
pause
