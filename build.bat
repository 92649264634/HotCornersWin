@echo off
setlocal
cd /d "%~dp0"

set "SDK=%~dp0..\dotnet-sdk\local\dotnet.exe"
if not exist "%SDK%" set "SDK=dotnet"

echo Building HotCornersWin v3.1 / Graphite (self-contained single file)...
"%SDK%" publish -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true ^
  -o .\dist

if errorlevel 1 (
  echo [ERROR] Build failed.
  exit /b 1
)
echo [OK] dist\HotCornersWin.exe
endlocal
