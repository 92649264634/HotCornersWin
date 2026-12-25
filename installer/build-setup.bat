@echo off
setlocal
cd /d "%~dp0"

echo [1/2] Build HotCornersWin.exe...
call ..\build.bat
if errorlevel 1 (
  echo [ERROR] App build failed.
  exit /b 1
)
if not exist "..\dist\HotCornersWin.exe" (
  echo [ERROR] Missing ..\dist\HotCornersWin.exe
  exit /b 1
)

set "ISCC="
where iscc >nul 2>nul
if not errorlevel 1 (
  for /f "delims=" %%i in ('where iscc') do if not defined ISCC set "ISCC=%%i"
)
if not defined ISCC if exist "%ProgramFiles(x86)%\Inno Setup 7\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 7\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 7\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 7\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not defined ISCC (
  echo [ERROR] ISCC.exe not found. Install Inno Setup 7.1 or newer and retry.
  exit /b 1
)

echo [2/2] Compile installer with Inno Setup...
echo Using: "%ISCC%"
"%ISCC%" "HotCornersWin.iss"
if errorlevel 1 (
  echo [ERROR] Installer compile failed.
  exit /b 1
)

echo.
echo [OK] ..\dist\Setup_HotCornersWin_v3.2.exe
endlocal
