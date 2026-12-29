#!/bin/bash
# Starts SFXEDTR, the editor for special effects, on a Mac, from the source of the engine. See editors/SFXEDTR/docs/man/README.md.
# A double-click in the Finder opens this in the Terminal.
cd "$(dirname "$0")/../.." || exit 1

stop() {
    echo
    printf '%s\n' "$@"
    echo
    read -r -p "Press Return to close this message. " _
    exit 1
}

if [ "$(uname -m)" != "arm64" ]; then
    stop "SHVLCHCK needs a Mac with Apple Silicon, such as an M1. Intel Macs do not work."
fi

# Where Microsoft's installer and install script put .NET, for a Terminal that does not know the folder yet.
if ! command -v dotnet >/dev/null 2>&1; then
    export PATH="$PATH:/usr/local/share/dotnet:$HOME/.dotnet"
fi

if ! dotnet --list-sdks 2>/dev/null | grep -q '^11\.'; then
    stop "The .NET 11 SDK is missing. SHVLCHCK needs it to build programs." \
        "Get the SDK for Arm64 macOS, not only the runtime, from this address, then double-click SFXEDTR.command again:" \
        "" \
        "    https://dotnet.microsoft.com/download/dotnet/11.0"
fi

failed() {
    stop "SFXEDTR did not start, or it ended with an error. The lines above say why. Copy them and ask for help with them." \
        "If SDL3 is the problem, check your internet connection and try again."
}

if [ ! -f artifacts/native/sdl3/osx-arm64/installed.txt ]; then
    echo "SHVLCHCK needs SDL3, which opens the window. It is downloaded once, and this needs the internet."
    dotnet run --project tools/Shvlchck.Cli -- setup || failed
fi

echo "Starting SFXEDTR. The first time takes about a minute."
dotnet build editors/SFXEDTR/src --nologo --verbosity quiet || failed

echo "Leave this window open while you use SFXEDTR. Closing it closes the editor."
dotnet run --no-build --project editors/SFXEDTR/src || failed
