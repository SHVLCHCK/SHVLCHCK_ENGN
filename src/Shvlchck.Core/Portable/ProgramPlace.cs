// 261229_code
// 261229_documentation
namespace Shvlchck.Core.Portable;

/// <summary>Where an exported game is on the disk.</summary>
/// <param name="Folder">The folder that has the program, or on macOS the one that has the <c>.app</c>.</param>
/// <param name="Obstacle">Why this place is no good for saves, or <see cref="PortableObstacle.None"/>.</param>
internal sealed record ProgramPlace(string Folder, PortableObstacle Obstacle)
{
    /// <summary>
    /// A part of the path of a downloaded app that macOS has not let go yet. Apple has no supported way to ask for this, so if the
    /// name ever changes, the game only says that nothing can be written there.
    /// </summary>
    private const string HiddenFolder = "/AppTranslocation/";

    private const string MacAppExtension = ".app";

    /// <summary>Finds the place of the running program, or null when the system does not tell its path.</summary>
    public static ProgramPlace? FindCurrent()
    {
        return Environment.ProcessPath is string programPath ? From(programPath, Path.GetTempPath()) : null;
    }

    /// <param name="programPath">The whole path of the program file.</param>
    /// <param name="temporaryFolder">The folder that the system empties by itself.</param>
    public static ProgramPlace From(string programPath, string temporaryFolder)
    {
        string folder = FindFolder(Path.GetFullPath(programPath));

        if (programPath.Replace('\\', '/').Contains(HiddenFolder, StringComparison.Ordinal))
        {
            return new ProgramPlace(folder, PortableObstacle.HiddenPlace);
        }

        string start = Path.TrimEndingDirectorySeparator(Path.GetFullPath(temporaryFolder)) + Path.DirectorySeparatorChar;
        bool isTemporary = programPath.StartsWith(start, StringComparison.OrdinalIgnoreCase);
        return new ProgramPlace(folder, isTemporary ? PortableObstacle.TemporaryPlace : PortableObstacle.None);
    }

    /// <summary>The program of a Mac is at Star.app/Contents/MacOS/Star, and nothing may be written inside the .app.</summary>
    private static string FindFolder(string programPath)
    {
        string folder = Path.GetDirectoryName(programPath)!;
        string? app = Path.GetDirectoryName(Path.GetDirectoryName(folder));
        return app is not null && Path.GetExtension(app) == MacAppExtension && Path.GetDirectoryName(app) is string beside
            ? beside
            : folder;
    }
}
