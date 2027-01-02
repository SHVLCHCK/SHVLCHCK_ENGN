// 261230_code
// 261230_documentation
using System.Security.Cryptography;
using System.Text;
using SHVLCHCK.Soundtrack.Core;

namespace Shvlchck.ComposingReferences;

/// <summary>Saves projects with the editor's code.</summary>
internal static class SavedText
{
    /// <summary>Gives the text of a project's file, with the same line ends on every computer.</summary>
    public static string Create(Project project)
    {
        string folder = Directory.CreateTempSubdirectory("shvlchck").FullName;

        try
        {
            string path = Path.Combine(folder, "song" + ProjectFile.Extension);
            ProjectFile.Save(path, project);
            return File.ReadAllText(path).ReplaceLineEndings("\n");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Gives the checksum of that text. ComposedReferences.cs in the tests calculates the same. Change both together.</summary>
    public static string GetChecksum(Project project)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Create(project))))[..16];
    }

    public static void WriteLines(string path, IEnumerable<string> lines)
    {
        File.WriteAllText(path, string.Concat(lines.Select(line => line + "\n")));
    }
}
