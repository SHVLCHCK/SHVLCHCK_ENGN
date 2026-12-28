// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Figures.Tests;

/// <summary>The people of "Well, Spoken", with their faces and movements, but without their pictures.</summary>
internal static class TestFigures
{
    private static readonly string[] Names = ["badger", "baker", "beekeeper", "child", "grandmother", "heroine", "smith"];

    static TestFigures()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(AppContext.BaseDirectory, "Data"));
        All = Names.ToDictionary(name => name, name => FigureFile.Load(data, $"figures/{name}.json"));
        Faces = data.Read("faces.json", FacesFile.Format);
        Movement = data.Read("movement.json", FigureMovementFile.Format);
    }

    public static IReadOnlyDictionary<string, FigureFile> All { get; }

    public static FacesFile Faces { get; }

    public static FigureMovementFile Movement { get; }
}
