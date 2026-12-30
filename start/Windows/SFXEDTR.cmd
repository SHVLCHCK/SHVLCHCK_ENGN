@echo off
setlocal
rem Starts SFXEDTR, the editor for special effects, from the source of the engine. See editors/SFXEDTR/docs/man/README.md.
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
echo Starting SFXEDTR. The first time takes about a minute.
dotnet build editors\SFXEDTR\src --nologo --verbosity quiet
if errorlevel 1 goto failed
echo Leave this window open while you use SFXEDTR. Closing it closes the editor.
dotnet run --no-build --project editors\SFXEDTR\src
if errorlevel 1 goto failed
exit /b 0

:nodotnet
echo.
echo The .NET 11 SDK is missing. SHVLCHCK needs it to build programs.
echo Get the SDK, not only the runtime, from this address, then double-click SFXEDTR.cmd again:
echo.
echo     https://dotnet.microsoft.com/download/dotnet/11.0
echo.
pause
exit /b 1

:failed
echo.
echo SFXEDTR did not start, or it ended with an error. The lines above say why. Copy them and ask for help with them.
echo If SDL3 is the problem, check your internet connection and try again.
echo.
pause
exit /b 1
