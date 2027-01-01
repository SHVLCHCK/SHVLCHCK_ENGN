// 261230_code
// 261230_documentation
using System.Security.Cryptography;
using System.Text;
using Shvlchck.Composing.Files;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Composing.Tests;

/// <summary>
/// What the old Soundtrack Editor saved. Its own code made these files, with tools/Shvlchck.ComposingReferences, whose Program.cs says
/// how to make them again.
/// </summary>
internal static class EditorReferences
{
    private static readonly string Folder =
        Path.Combine(SavedSchema.FindRepository(), "tests", "Shvlchck.Composing.Tests", "References");

    public static byte[] Read(string name)
    {
        return File.ReadAllBytes(Path.Combine(Folder, name));
    }

    /// <summary>Gives the values of each line of a list. Tabs separate them.</summary>
    public static IEnumerable<string[]> ReadLines(string name)
    {
        return File.ReadLines(Path.Combine(Folder, name)).Select(line => line.Split('\t'));
    }

    /// <summary>Gives the text of a project's file. Lines end differently on Windows, in the editor as in the engine, so they do not count.</summary>
    public static string Save(SoundtrackProject project)
    {
        return Encoding.UTF8.GetString(ProjectWriter.Write(project)).ReplaceLineEndings("\n");
    }

    /// <summary>Gives the checksum of that text. SavedText.cs in the tool calculates the same. Change both together.</summary>
    public static string GetChecksum(SoundtrackProject project)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Save(project))))[..16];
    }
}
