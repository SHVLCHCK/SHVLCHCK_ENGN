// 261231_code
// 261231_documentation
using System.IO.Compression;
using Shvlchck.Cli.External;

namespace Shvlchck.Cli.Export;

/// <summary>Puts an exported game into a zip, next to the game's source or in a folder that somebody chose.</summary>
internal sealed class GameRelease(IProgramRunner programs)
{
    private const string FolderName = "release";

    /// <summary>Returns the release folder of a game, or null for a program without a src folder, which stays in artifacts/export.</summary>
    /// <param name="projectPath">The full path of the project.</param>
    public static string? FindFolder(string projectPath)
    {
        return ExportedProgram.HasSourceFolder(projectPath)
            ? Path.Combine(ExportedProgram.FindProgramFolder(projectPath), FolderName)
            : null;
    }

    /// <summary>Moves the exported game into a zip in the release folder. The zip of an earlier export is replaced.</summary>
    /// <param name="exportFolder">The folder with the .exe or .app and the files that belong to it. It is deleted afterwards.</param>
    /// <param name="releaseFolder">The result of <see cref="FindFolder"/>, or another folder.</param>
    /// <param name="name">What to call the zip.</param>
    /// <param name="platform">The system that the game was exported for.</param>
    /// <returns>The path of the zip.</returns>
    public async Task<string> MoveToZipAsync(string exportFolder, string releaseFolder, string name, ExportPlatform platform)
    {
        string zipName = $"{name}{platform.ZipNameEnding}.zip";

        // The zip is made beside the folder, because it would otherwise become part of itself.
        string unfinishedPath = Path.Combine(Path.GetDirectoryName(exportFolder)!, zipName);
        string zipPath = Path.Combine(releaseFolder, zipName);

        if (platform == ExportPlatform.MacOS)
        {
            // Other ways to make a zip can lose the information that the program inside may be run.
            await programs.RunAsync("ditto", "-c", "-k", exportFolder, unfinishedPath);
        }
        else
        {
            File.Delete(unfinishedPath);
            await ZipFile.CreateFromDirectoryAsync(exportFolder, unfinishedPath, CompressionLevel.SmallestSize, includeBaseDirectory: false);
        }

        // The old zip is replaced only now, so it stays when something goes wrong before.
        Directory.CreateDirectory(releaseFolder);
        File.Move(unfinishedPath, zipPath, overwrite: true);
        Directory.Delete(exportFolder, recursive: true);
        return zipPath;
    }
}
