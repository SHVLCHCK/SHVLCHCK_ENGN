// 261231_code
// 261231_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Cli.Figures;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

public sealed class FiguresCommandTests : IDisposable
{
    private const string Post = """
        { "$schema": "../../../schemas/block-figure.schema.json", "formatVersion": 1, "pixelsPerUnit": 4, "height": 10, "degreesFromAbove": 0,
          "lineColor": "#000000", "lineWidth": 0.5,
          "build": { "joints": { "post": { "at": [0, 0, 0] } }, "parts": [ { "picture": "post", "on": "post" } ] },
          "pictures": { "post": { "around": [0, 90], "blocks": [ { "at": [0, 5, 0], "size": [2, 10, 6], "color": "#ff0000" } ] } } }
        """;

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();
    private readonly PretendGame game;

    public FiguresCommandTests()
    {
        game = new PretendGame(folder);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((BlockFigureFile.Format.CreateSchema(), "schemas/block-figure.schema.json"));
    }

    [Fact]
    public void AFigureBecomesAPictureAndAFile()
    {
        WriteFigure("post.json", Post);

        Assert.Equal(ExitCode.Success, Run());

        JsonObject figure = JsonNode.Parse(File.ReadAllText(PathToFigure("post.json")))!.AsObject();
        Assert.Equal("../../../../schemas/jointed-figure.schema.json", (string?)figure["$schema"]);
        Assert.Equal("figures/post.png", (string?)figure["picture"]);
        Assert.Contains("Figures drawn: 1. Files that changed: 2.", output.ToString());
    }

    [Fact]
    public void ABlockIsAsWideAsItLooksFromEachSide()
    {
        WriteFigure("post.json", Post);
        Run();

        Assert.Equal(6 * 4, MeasureColored(side: 0).X);
        Assert.Equal(2 * 4, MeasureColored(side: 1).X);
        Assert.Equal(10 * 4, MeasureColored(side: 0).Y);
    }

    [Fact]
    public void ThePartHangsWhereItsJointIs()
    {
        WriteFigure("post.json", Post);
        Run();

        // The joint is in the middle of the lower end of the block.
        JsonArray area = ReadArea(side: 0);
        Image picture = Image.FromPng(File.ReadAllBytes(PathToFigure("post.png")), "post.png");
        int x = (int)area[0]! + (int)(float)area[4]!;
        int y = (int)area[1]! + (int)(float)area[5]!;
        Assert.True(picture.GetPixel(x, y - 2).Alpha > 0.9f);
        Assert.True(picture.GetPixel(x, y + 1).Alpha < 0.1f);
    }

    [Fact]
    public void ASecondRunWritesOnlyWhatChanged()
    {
        WriteFigure("post.json", Post);
        Run();
        output.GetStringBuilder().Clear();

        Run();

        Assert.Contains("Figures drawn: 1. Files that changed: 0.", output.ToString());
    }

    [Theory]
    [InlineData("\"size\": [2, 10, 6]", "\"size\": [2, 10]", "post.json, line 4", "This needs 3 numbers, the length, the height and the width, but it has 2.")]
    [InlineData("\"at\": [0, 5, 0]", "\"at\": [0, 5]", "post.json, line 4", "This needs 3 numbers, forward, up and to the right, but it has 2.")]
    [InlineData("\"height\": 10", "\"height\": -1", "post.json, line 1", "'height'")]
    [InlineData("\"picture\": \"post\", \"on\"", "\"picture\": \"pole\", \"on\"", "post.json", "post")]
    [InlineData("\"on\": \"post\"", "\"on\": \"pole\"", "post.json", "pole")]
    public void AMistakeNamesTheFile(string right, string wrong, string place, string message)
    {
        WriteFigure("post.json", Post.Replace(right, wrong));

        Assert.Equal(ExitCode.Failed, Run());

        Assert.Contains(place, errors.ToString());
        Assert.Contains(message, errors.ToString());
        Assert.False(File.Exists(PathToFigure("post.png")));
    }

    [Fact]
    public void AGameWithoutFiguresIsExplained()
    {
        Assert.Equal(ExitCode.Failed, Run());
        Assert.Contains("There is no folder", errors.ToString());
    }

    private int Run()
    {
        return new FiguresCommand(output, errors).Run(game.ProgramFolder);
    }

    private void WriteFigure(string name, string contents)
    {
        string path = Path.Combine(game.ProgramFolder, "figures", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
    }

    private string PathToFigure(string name)
    {
        return Path.Combine(game.ProgramFolder, "data", "figures", name);
    }

    private JsonArray ReadArea(int side)
    {
        return JsonNode.Parse(File.ReadAllText(PathToFigure("post.json")))!["pictures"]!["post"]!["sides"]![side]!["inside"]!.AsArray();
    }

    /// <summary>Counts the columns and rows of a side in which something is drawn.</summary>
    private Vector2 MeasureColored(int side)
    {
        int[] area = [.. ReadArea(side).Take(4).Select(number => (int)number!)];
        Image picture = Image.FromPng(File.ReadAllBytes(PathToFigure("post.png")), "post.png");
        int columns = Enumerable.Range(area[0], area[2]).Count(x => Enumerable.Range(area[1], area[3]).Any(y => picture.GetPixel(x, y).Alpha > 0.5f));
        int rows = Enumerable.Range(area[1], area[3]).Count(y => Enumerable.Range(area[0], area[2]).Any(x => picture.GetPixel(x, y).Alpha > 0.5f));
        return new Vector2(columns, rows);
    }
}
