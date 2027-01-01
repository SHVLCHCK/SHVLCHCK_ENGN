// 270101_code
// 270101_documentation
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shvlchck.Games.Spaces.Map;

/// <summary>
/// The small file with the tests that failed the last time, from which the map gets its red places. The tests in
/// <c>tests/Shvlchck.Spaces.Tests</c> write it. It is not part of the game, so git and an exported game do not have it.
/// </summary>
internal static class FailingTests
{
    /// <summary>Where the file is in the repository.</summary>
    public const string FileName = "artifacts/spaces/failing-tests.json";

    /// <summary>Finds the file, from the folder with the data of this game.</summary>
    /// <param name="dataFolder">The folder, which is <c>games/Spaces/src/data</c> in the repository.</param>
    public static string FindPath(string dataFolder)
    {
        return Path.GetFullPath(Path.Combine(dataFolder, "../../../..", FileName));
    }

    /// <summary>Reads for each test that failed which spaces it used.</summary>
    /// <param name="path">The file, or null when there is none, such as in an exported game.</param>
    /// <returns>The spaces by the name of the test. Without a file that can be read, nothing failed.</returns>
    public static IReadOnlyDictionary<string, string[]> Read(string? path)
    {
        try
        {
            return path is null || !File.Exists(path)
                ? new Dictionary<string, string[]>()
                : JsonSerializer.Deserialize(File.ReadAllText(path), FailingTestsJson.Default.DictionaryStringStringArray) ?? [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // Red places only help who works on the game. The game has to start without them too.
            return new Dictionary<string, string[]>();
        }
    }

    /// <summary>Writes the file in place of the one before.</summary>
    public static void Write(string path, IReadOnlyDictionary<string, string[]> spacesByTest)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        Dictionary<string, string[]> sorted = spacesByTest.OrderBy(test => test.Key, StringComparer.Ordinal).ToDictionary();
        File.WriteAllText(path, JsonSerializer.Serialize(sorted, FailingTestsJson.Default.DictionaryStringStringArray));
    }

    /// <summary>Gives the names of all spaces that the map shows red.</summary>
    /// <param name="dataFolder">The folder with the data, or null when the data is packed into the game.</param>
    public static IReadOnlySet<string> FindSpaces(string? dataFolder)
    {
        return Read(dataFolder is null ? null : FindPath(dataFolder)).Values.SelectMany(spaces => spaces).ToHashSet();
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Dictionary<string, string[]>))]
internal sealed partial class FailingTestsJson : JsonSerializerContext;
