@echo off
setlocal
rem Starts the shelf of SHVLCHCK, which needs the source of the engine. See editors/Shelf/docs/man/README.md.
cd /d "%~dp0..\.."

where dotnet >nul 2>nul
if errorlevel 1 goto nodotnet
dotnet --list-sdks | findstr /b "11." >nul
if errorlevel 1 goto nodotnet

if exist "artifacts\native\sdl3\win-x64\installed.txt" goto build
echo SHVLCHCK needs SDL3, which opens the window. It is downloaded once, and this needs the internet.
dotnet run --project tools\Shvlchck.Cli -- setup
if errorlevel 1 goto failed

:build
echo Starting the shelf. The first time takes about a minute.
dotnet build editors\Shelf\src --nologo --verbosity quiet
if errorlevel 1 goto failed
start "" "%CD%\editors\Shelf\src\bin\Debug\net11.0\Shelf.exe"
exit /b 0

:nodotnet
echo.
echo The .NET 11 SDK is missing. SHVLCHCK needs it to build programs.
echo Get the SDK, not only the runtime, from this address, then double-click Shelf.cmd again:
echo.
echo     https://dotnet.microsoft.com/download/dotnet/11.0
echo.
pause
exit /b 1

:failed
echo.
echo The shelf did not start. The lines above say why. Copy them and ask for help with them.
echo If SDL3 is the problem, check your internet connection and try again.
echo.
pause
exit /b 1
