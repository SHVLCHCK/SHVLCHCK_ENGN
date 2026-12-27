// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.DeepSett.Tests;

/// <summary>A copy of the game's data in the temporary folder, for a test that changes a file.</summary>
internal sealed class TemporaryDataFolder : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("shvlchck-deepsett-").FullName;

    public TemporaryDataFolder()
    {
        foreach (string file in Directory.EnumerateFiles(TestData.Folder, "*", SearchOption.AllDirectories))
        {
            string copy = Path.Combine(folder, Path.GetRelativePath(TestData.Folder, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }

        Data = GameData.OpenFolder(folder);
    }

    public GameData Data { get; private set; }

    /// <summary>Replaces a text in a file. It must be there exactly once. Lines end with \n, also in a CRLF checkout.</summary>
    public void Change(string fileName, string oldText, string newText)
    {
        string path = Path.Combine(folder, fileName);
        string content = File.ReadAllText(path).ReplaceLineEndings("\n");
        Assert.Equal(2, content.Split(oldText).Length);
        File.WriteAllText(path, content.Replace(oldText, newText));
    }

    /// <summary>Replaces the map of the area with a drawing that uses the same legend.</summary>
    public void DrawArea(params string[] rows)
    {
        string path = Path.Combine(folder, "areas", "test-area.json");
        string content = File.ReadAllText(path);
        string start = content[..(content.IndexOf("\"rows\": [", StringComparison.Ordinal) + "\"rows\": [".Length)];
        File.WriteAllText(path, $"{start}\n{string.Join(",\n", rows.Select(row => $"\"{row}\""))}\n] }} }}");
    }

    /// <summary>Writes a whole file of the data, in the place of the one that is there.</summary>
    public void Write(string fileName, string content)
    {
        File.WriteAllText(Path.Combine(folder, fileName), content);
    }

    /// <summary>
    /// Replaces the test area with one that has things to find. <c>C</c> is a chest, <c>G</c> a door, <c>K</c> soft ground with something
    /// below it, <c>M</c> a heap of earth, <c>,</c> soft ground, <c>F</c> a campfire, <c>2</c> the baker and <c>r</c> a rat.
    /// </summary>
    /// <param name="inChest">The item in the chest, or null when the drawing has none.</param>
    /// <param name="forDoor">The item that the door needs, or null when the drawing has no door.</param>
    /// <param name="buried">The item below the ground at <c>K</c>, or null when the drawing has none.</param>
    /// <param name="rows">The rows of the map.</param>
    public void DrawFindingArea(string? inChest, string? forDoor, string? buried, params string[] rows)
    {
        string groups = string.Concat(
            inChest is null ? "" : $"\"chests\": {{ \"test-chest\": \"{inChest}\" }},",
            forDoor is null ? "" : $"\"doors\": {{ \"test-door\": \"{forDoor}\" }},",
            buried is null ? "" : $"\"buried\": {{ \"test-buried\": \"{buried}\" }},");
        Write(
            Path.Combine("areas", "test-area.json"),
            $$"""
            {
              "formatVersion": 1,
              "name": "Finding",
              "place": "forest",
              {{groups}}
              "map": {
                "legend": {
                  ".": { "shape": "empty" },
                  "S": { "shape": "empty", "mark": "start" },
                  "#": { "shape": "solid" },
                  ",": { "shape": "empty", "mark": "soft-ground" },
                  "C": { "shape": "solid", "mark": "test-chest" },
                  "G": { "shape": "solid", "mark": "test-door" },
                  "K": { "shape": "empty", "mark": "test-buried" },
                  "M": { "shape": "solid", "mark": "earth-heap" },
                  "F": { "shape": "solid", "mark": "campfire" },
                  "2": { "shape": "solid", "mark": "baker" },
                  "r": { "shape": "empty", "mark": "rat" }
                },
                "rows": [
            {{string.Join(",\n", rows.Select(row => $"\"{row}\""))}}
                ]
              }
            }
            """);
    }

    /// <summary>
    /// Makes a game with two areas. In both, <c>E</c> is the exit to the place <c>A</c> in the other one, and <c>F</c> is a campfire,
    /// <c>1</c> the beekeeper and <c>2</c> the baker. All other characters are those of the test area.
    /// </summary>
    /// <param name="first">The rows of <c>areas/first.json</c>, where the game begins.</param>
    /// <param name="second">The rows of <c>areas/second.json</c>.</param>
    public void DrawTwoAreas(string[] first, string[] second)
    {
        File.WriteAllText(
            Path.Combine(folder, "areas.json"), """{ "formatVersion": 1, "areas": ["areas/first.json", "areas/second.json"] }""");
        WriteArea("First", exitTo: "areas/second.json", first);
        WriteArea("Second", exitTo: "areas/first.json", second);

        // An open folder does not notice new files.
        Data = GameData.OpenFolder(folder);
    }

    private void WriteArea(string name, string exitTo, string[] rows)
    {
        string content = $$"""
            {
              "formatVersion": 1,
              "name": "{{name}}",
              "place": "forest",
              "exits": {
                "way-out": { "leadsTo": "{{exitTo}}", "place": "arrival" }
              },
              "places": {
                "arrival": { "facing": "right" }
              },
              "map": {
                "legend": {
                  ".": { "shape": "empty" },
                  "S": { "shape": "empty", "mark": "start" },
                  "#": { "shape": "solid" },
                  "E": { "shape": "empty", "mark": "way-out" },
                  "A": { "shape": "empty", "mark": "arrival" },
                  "F": { "shape": "solid", "mark": "campfire" },
                  "1": { "shape": "solid", "mark": "beekeeper" },
                  "2": { "shape": "solid", "mark": "baker" },
                  "T": { "shape": "solid", "mark": "tree" },
                  "r": { "shape": "empty", "mark": "rat" },
                  "b": { "shape": "empty", "mark": "boar" }
                },
                "rows": [
            {{string.Join(",\n", rows.Select(row => $"\"{row}\""))}}
                ]
              }
            }
            """;
        File.WriteAllText(Path.Combine(folder, "areas", $"{name.ToLowerInvariant()}.json"), content);
    }

    public void Dispose()
    {
        Data.Dispose();
        Directory.Delete(folder, recursive: true);
    }
}
