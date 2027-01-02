// 270101_code
// 270101_documentation
namespace Shvlchck.Editors.IMGEDTR.Manual;

/// <summary>A game with only what the editor looks at: its name, and a stand-in for a figure.</summary>
internal sealed class SmallGame : IDisposable
{
    private const string StandIn = "placeholder_figure";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("imgedtr-manual-");

    public SmallGame()
    {
        string data = Directory.CreateDirectory(Path.Combine(folder.FullName, "src", "data")).FullName;
        File.WriteAllText(
            Path.Combine(data, "game.json"),
            """
            {
              "formatVersion": 1,
              "id": "star-catch",
              "title": "Star Catch",
              "publisher": "Shovelchick",
              "version": "0.1.0",
              "window": { "width": 1280, "height": 720 },
              "stepsPerSecond": 60
            }
            """);
        string figures = Path.Combine(ManualFolder.Editor, "..", "..", "games", "Spaces", "src", "data", "figures", "finished-pictures");

        foreach (string end in new[] { ".json", ".png" })
        {
            File.Copy(Path.Combine(figures, StandIn + end), Path.Combine(data, StandIn + end));
        }
    }

    public string Folder => folder.FullName;

    public void Dispose()
    {
        folder.Delete(recursive: true);
    }
}
