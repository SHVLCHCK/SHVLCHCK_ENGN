// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Composing.Files;

/// <summary>Opens and saves the project files of the Soundtrack Editor.</summary>
internal static class ProjectFiles
{
    /// <summary>The ending that the editor gives its files. In a game's data, the same files end in ".song".</summary>
    public const string Extension = ".SHVLCHCK_SNDTRK_project";

    /// <summary>The ending of the oldest files. They can be opened, and are saved with the new one.</summary>
    public const string OldestExtension = ".shvlproj";

    /// <exception cref="ShvlchckException">Thrown when the file is not a project or has mistakes. The message lists all of them.</exception>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The system does not allow reading it.</exception>
    public static SoundtrackProject Open(string path)
    {
        return ProjectReader.Read(File.ReadAllBytes(path), path);
    }

    /// <summary>Saves a project, in a new folder if it has to. An old file stays whole until the new one is complete.</summary>
    /// <param name="path">The file.</param>
    /// <param name="project">The project.</param>
    /// <param name="canReplace">Whether a file that is there may be replaced. Without that, saving fails when there is one.</param>
    /// <exception cref="IOException">The file cannot be written. An old one is still as it was.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, because the system does not allow it.</exception>
    public static void Save(string path, SoundtrackProject project, bool canReplace = true)
    {
        byte[] contents = ProjectWriter.Write(project);
        string fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        FileReplacement.Write(fullPath, contents, canReplace);
    }
}
