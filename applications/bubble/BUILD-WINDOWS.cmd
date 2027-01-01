@echo off
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo Install the free .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0 first.
  pause
  exit /b 1
)
dotnet run --project Bubble.Tests
if errorlevel 1 goto fail
dotnet publish Bubble -c Release -r win-x64 --self-contained true -o publish
if errorlevel 1 goto fail
start "" "%~dp0publish\Bubble.exe"
exit /b 0
:fail
echo Bubble build failed. Copy the error to the developer.
pause
exit /b 1
