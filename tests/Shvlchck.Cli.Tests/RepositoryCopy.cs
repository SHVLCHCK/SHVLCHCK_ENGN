// 270101_code
// 261230_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>Copies parts of the real repository to a temporary folder, so that a test can change or compare them.</summary>
internal static class RepositoryCopy
{
    private static readonly string[] OutputFolders = ["bin", "obj", "release"];

    /// <summary>Copies what a game in a folder of its own needs from the engine to be built, tested and played, without any game.</summary>
    /// <param name="folder">The copy of the repository.</param>
    public static void AddEngine(TemporaryFolder folder)
    {
        Add(
            folder,
            "Shvlchck.slnx",
            ".editorconfig",
            "Directory.Build.props",
            "Directory.Packages.props",
            "LICENSE",
            "global.json",
            "build",
            "schemas",
            "src",
            "tests/Directory.Build.props",
            "tests/Shared",
            "tools/Shvlchck.Cli",
            "tools/Shvlchck.PictureLibrary",
            "artifacts/native/sdl3");
    }

    /// <param name="folder">The copy of the repository.</param>
    /// <param name="paths">Folders and files, as paths from the repository.</param>
    public static void Add(TemporaryFolder folder, params string[] paths)
    {
        foreach (string path in paths)
        {
            string source = Path.Combine(SavedSchema.FindRepository(), path);

            if (File.Exists(source))
            {
                CopyFile(source, folder.PathTo(path));
                continue;
            }

            // The files of builds may change while this test runs.
            foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
                .Where(file => !IsBuildOutput(Path.GetRelativePath(source, file))))
            {
                CopyFile(file, folder.PathTo(path, Path.GetRelativePath(source, file)));
            }
        }
    }

    private static bool IsBuildOutput(string relativePath)
    {
        return relativePath.Split(Path.DirectorySeparatorChar).Any(OutputFolders.Contains);
    }

    private static void CopyFile(string source, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(source, target);
    }
}
