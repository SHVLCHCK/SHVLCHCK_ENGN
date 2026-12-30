// 261230_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Core.Portable;

namespace Shvlchck.Cli.Export;

/// <summary>Writes the text that lies beside an exported game, for somebody who only wants to play.</summary>
internal static class PlayerNotes
{
    public const string FileName = "README.txt";

    /// <summary>Creates the text.</summary>
    /// <param name="game">The game.</param>
    /// <param name="platform">The system that it was exported for.</param>
    /// <param name="hasManual">Whether the manual is beside the game too.</param>
    public static string Create(GameDetails game, ExportPlatform platform, bool hasManual)
    {
        bool isMac = platform == ExportPlatform.MacOS;
        List<string> parts =
        [
            $"{game.Title}\nVersion {game.Version}, by {game.Publisher}",
            isMac ? DescribeStartOnMac(game) : DescribeStartOnWindows(game),
        ];

        if (hasManual)
        {
            parts.Add($"""
                THE MANUAL

                Open {GameDownload.ManualPath}. It needs no internet connection.
                """);
        }

        parts.Add(DescribeFiles(game, isMac));

        if (game.CanBePortable)
        {
            parts.Add(DescribePortable(game, isMac));
            parts.Add(DescribeChanges(game, isMac));
        }

        string text = string.Join("\n\n\n", parts) + "\n";
        return text.ReplaceLineEndings(isMac ? "\n" : "\r\n");
    }

    private static string DescribeStartOnWindows(GameDetails game)
    {
        return $"""
            HOW TO START

            1. Unpack the whole zip into a folder of your own. Do not start it from inside the zip.
            2. Start {game.FileName}.exe. Nothing needs to be installed.

            You need 64-bit Windows 10 or newer, and a graphics card with Direct3D 12.

            If Windows says that it protected your PC, choose "More info" and then "Run anyway". It says so about every program
            that few people have downloaded so far.
            """;
    }

    private static string DescribeStartOnMac(GameDetails game)
    {
        return $"""
            HOW TO START

            1. Unpack the zip, and move {game.FileName}.app to a folder of your own with Finder.
            2. Open it. macOS says that it could not verify the program. Close the message.
            3. In System Settings, choose Privacy & Security, scroll down to Security, and choose Open Anyway.

            Steps 2 and 3 are only needed the first time. You need a Mac with Apple Silicon and macOS {GetOldestMacOS()} or newer.
            """;
    }

    private static string DescribeFiles(GameDetails game, bool isMac)
    {
        string way = isMac
            ? $"""
                    ~/Library/Application Support/{game.Publisher}/{game.Id}

                To open it, choose Go and then Go to Folder in Finder, and paste this line.
                """
            : $"""
                    %APPDATA%\{game.Publisher}\{game.Id}

                To open it, press the Windows key and R together, paste this line, and press Enter.
                """;

        return $"""
            WHERE YOUR FILES ARE

            What {game.Title} saves by itself, such as your settings, is in this folder:

            {way}

            A new version uses the same files. If you delete {game.Title}, they stay.
            """;
    }

    private static string DescribePortable(GameDetails game, bool isMac)
    {
        string program = GetProgramName(game, isMac);
        string start = game.PortableLine is string line
            ? $"Choose \"{line}\" on the page with the settings."
            : $"Make an empty folder with the name {PortableFolder.FolderName} beside {program}, and start it.";
        string end = game.PortableLine is null ? "" : $"""

            - To stop it, choose the same line again. Your saved files go back to the folder above, and the folder {PortableFolder.FolderName}
              is packed into a zip beside {program}.
            """;

        return $"""
            TAKE IT WITH YOU

            {game.Title} can keep your saved files and settings beside itself, such as on a USB stick.

            - {start}
            - They are then in the folder {PortableFolder.FolderName} beside {program}.
            - To take everything with you, copy the whole folder that has {program}.
            - To install a new version, replace {program} and leave the folder {PortableFolder.FolderName} where it is.{end}
            """;
    }

    private static string DescribeChanges(GameDetails game, bool isMac)
    {
        string program = GetProgramName(game, isMac);

        return $"""
            CHANGE THE GAME

            You can change the pictures, sounds, texts, levels and numbers of {game.Title}.

            - Make the game portable. All its files are then in {PortableFolder.GameDisplayName} beside {program}.
            - Change a file there, and start the game again.
            - Or put only the changed files into a folder with the name {PlayerFiles.ModsFolderName} beside {program}, with the same names and
              folders as in {PortableFolder.GameDisplayName}. This works without making the game portable, and it counts first.
            - When a file has a mistake, the game says what is wrong and uses its own file.
            - Delete a changed file to have the original one again.
            - A new version of the game keeps the files that you changed, and renews all others.
            """;
    }

    private static string GetProgramName(GameDetails game, bool isMac)
    {
        return isMac ? $"{game.FileName}.app" : $"{game.FileName}.exe";
    }

    private static string GetOldestMacOS()
    {
        return ExportPlatform.OldestMacOSVersion.Split('.')[0];
    }
}
