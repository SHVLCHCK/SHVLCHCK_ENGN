// 261230_code
// 261230_documentation
// Only in Common Ground.
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Games.CommonGround.Art;
using Shvlchck.Graphics;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The pieces of the fence come from text files.</summary>
public sealed class FenceArtTests
{
    private const string Command = "dotnet run --project games/CommonGround/art -- games/CommonGround";

    /// <summary>Another processor can round a place a tiny bit differently, and a pixel at an edge then changes.</summary>
    private const double SmallShareOfPixels = 0.0005;

    [Fact]
    public void ThePictureAndItsPlacesMatchTheTextFiles()
    {
        FenceArt art = FenceArt.Draw(Path.GetDirectoryName(GameFolder.Source)!);
        string dataFolder = Path.Combine(GameFolder.Source, "data");
        using GameData data = GameData.OpenFolder(dataFolder);
        Image saved = Image.Load(data, FenceArt.PictureName);
        Assert.True((art.Picture.Width, art.Picture.Height) == (saved.Width, saved.Height), $"The size is old. Run:\n{Command}");
        int different = Enumerable.Range(0, saved.Width * saved.Height)
            .Count(pixel => art.Picture.GetPixel(pixel % saved.Width, pixel / saved.Width) != saved.GetPixel(pixel % saved.Width, pixel / saved.Width));
        Assert.True(different <= SmallShareOfPixels * saved.Width * saved.Height, $"{different} pixels are old. Run:\n{Command}");

        JsonNode things = JsonNode.Parse(File.ReadAllText(Path.Combine(dataFolder, "ground/ground.json")))!["things"]!;

        foreach ((string name, string place) in art.DescribePieces())
        {
            JsonNode thing = things[name] ?? throw new InvalidOperationException($"ground.json has no '{name}'.");
            JsonNode expected = JsonNode.Parse(place)!;
            Assert.True(JsonNode.DeepEquals(expected["part"], thing["part"]), $"'{name}' is at {expected["part"]!.ToJsonString()}.");
            Assert.Equal((int)expected["below"]!, (int)thing["below"]!);
            Assert.Equal(FenceArt.PictureName, (string?)thing["picture"]);
        }
    }
}
