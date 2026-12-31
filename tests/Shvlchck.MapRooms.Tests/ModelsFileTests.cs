// 261231_code
// 261231_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.MapRooms.Tests;

public sealed class ModelsFileTests
{
    private const string Barrel = """
        {
          "formatVersion": 1,
          "lineColor": "#201008",
          "line": 0.03,
          "tilesPerPicture": 2,
          "models": {
            "barrel": {
              "pieces": [
                { "shape": "round", "at": [0, 0, 0], "size": [0.6, 0.8, 0.6], "color": "#8A5A30" },
                { "shape": "box", "at": [0, 0.3, 0], "size": [0.7, 0.1, 0.7], "color": "#404040", "turned": [0, 45, 0] }
              ]
            }
          }
        }
        """;

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((ModelsFile.Format.CreateSchema(), "schemas/models.schema.json"));
    }

    [Fact]
    public void AFileWithoutMistakesIsRead()
    {
        ModelsFile file = Load(Barrel);

        Assert.Equal(2, file.Models["barrel"].Pieces.Count);
        Assert.Empty(file.ListPictures());
    }

    [Theory]
    [InlineData("\"at\": [0, 0, 0]", "\"at\": [0, 0]", "models.json, line 9, column 35: This needs 3 numbers: to the right")]
    [InlineData("\"size\": [0.7, 0.1, 0.7]", "\"size\": [0.7]", "models.json, line 10, column 54: This needs 3 numbers: the width")]
    [InlineData("\"turned\": [0, 45, 0]", "\"turned\": [45]", "models.json, line 10, column 101: This needs 3 numbers, in degrees")]
    public void AWrongCountOfNumbersIsNamedWithItsLine(string right, string wrong, string message)
    {
        Assert.Contains(right, Barrel, StringComparison.Ordinal);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(Barrel.Replace(right, wrong, StringComparison.Ordinal)));

        Assert.StartsWith($"{MapRoomsErrorCodes.WrongModels}: {message}", mistake.Message, StringComparison.Ordinal);
    }

    private static ModelsFile Load(string contents)
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo("models.json"), contents);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return ModelsFile.Load(data, "models.json");
    }
}
