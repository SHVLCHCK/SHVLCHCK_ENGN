// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.MapViews;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws a small map with the real graphics card. A tile is eight pixels, and every thing is one plain color.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class MapGroundDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const int PixelsOfTile = 8;
    private static readonly string[] Things = ["fence", "up-down", "corner", "gate", "gate-side", "tree"];

    private static readonly IReadOnlyDictionary<char, string> Marks = new Dictionary<char, string>
    {
        ['f'] = "fence", ['G'] = "gate", ['t'] = "tree",
    };

    [Fact]
    public void AFenceHasThePieceThatFitsItsNeighbors()
    {
        Color[,] tiles = DrawTiles(
            "........",
            "..ffff..",
            "..f..f..",
            "..f..G..",
            "..f..f..",
            "..fffft.",
            "........",
            "........");

        Assert.Equal(tiles[2, 6], tiles[5, 6]);
        Assert.Equal(tiles[2, 6], tiles[2, 2]);
        Assert.Equal(tiles[2, 5], tiles[2, 3]);
        Assert.Equal(tiles[2, 5], tiles[5, 5]);
        Assert.Equal(tiles[3, 6], tiles[4, 2]);
        Color[] all = [tiles[2, 6], tiles[2, 5], tiles[3, 6], tiles[5, 4], tiles[6, 2], tiles[0, 0]];
        Assert.Equal(all.Length, all.Distinct().Count());
    }

    [Fact]
    public void AGateLooksOtherInAFenceThatGoesUp()
    {
        Color[,] tiles = DrawTiles(
            "........",
            "..fGf...",
            "........",
            ".....f..",
            ".....G..",
            ".....f..",
            "........",
            "........");

        Assert.NotEqual(tiles[3, 6], tiles[5, 3]);
    }

    [Fact]
    public void AThingThatTheFileDoesNotHaveIsExplained()
    {
        using MapGround ground = Load("...");
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => ground.DrawThing(Frame, "chest", 0, 0));

        Assert.Contains("SHV26001", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("'things' has no 'chest'", mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>Gives the color in the middle of each tile, by column and row.</summary>
    private Color[,] DrawTiles(params string[] rows)
    {
        using MapGround ground = Load(rows);
        Camera view = new() { ViewHeight = rows.Length, Target = new Vector3(rows[0].Length / 2f, rows.Length / 2f, 0f) };
        Frame.UseCamera(view);
        MapOrder order = new();
        ground.Draw(Frame, TilesInView.Find(view, Frame.ScreenSize), order);
        order.Sort();

        for (int index = 0; index < order.Count; index++)
        {
            Assert.True(ground.DrawStanding(Frame, order[index]));
        }

        Image picture = Draw();
        Color[,] colors = new Color[rows[0].Length, rows.Length];

        for (int row = 0; row < rows.Length; row++)
        {
            for (int column = 0; column < rows[0].Length; column++)
            {
                colors[column, row] = picture.GetPixel(
                    (column * PixelsOfTile) + (PixelsOfTile / 2), Size - 1 - ((row * PixelsOfTile) + (PixelsOfTile / 2)));
            }
        }

        return colors;
    }

    private MapGround Load(params string[] rows)
    {
        using TemporaryFolder folder = new();
        TestImages.CreatePlain(12, 8, Color.White).SavePng(folder.PathTo("grounds.png"));
        Image things = new(Things.Length * 2, 2);

        for (int x = 0; x < things.Width; x++)
        {
            things.SetPixel(x, 0, new Color((x / 2) * 0.15f, 0.1f, 0.9f - ((x / 2) * 0.15f)));
            things.SetPixel(x, 1, things.GetPixel(x, 0));
        }

        things.SavePng(folder.PathTo("things.png"));
        IEnumerable<string> entries = Things.Select((name, index) => $$"""
            "{{name}}": { "part": { "x": {{index * 2}}, "y": 0, "width": 2, "height": 2 }, "below": 0, "isFlat": false{{(name == "gate" ? ", \"fromSide\": \"gate-side\"" : string.Empty)}} }
            """);
        File.WriteAllText(folder.PathTo("ground.json"), $$"""
            {
              "formatVersion": 1, "groundPicture": "grounds.png", "thingPicture": "things.png", "pixelsPerTile": 2,
              "groundTiles": 1, "patternTiles": 1, "ground": { "x": 0, "y": 0 }, "wallTop": { "x": 0, "y": 2 }, "wallFront": { "x": 0, "y": 4 },
              "laidGrounds": {}, "things": { {{string.Join(", ", entries)}} },
              "fences": {
                "fence": {
                  "joins": ["gate"],
                  "pieces": {
                    "up-down": "up-down", "right-down": "corner", "down-left": "corner", "up-right": "corner", "up-left": "corner"
                  }
                }
              }
            }
            """);
        return MapGround.Load(GameData.OpenFolder(folder.FullPath), "ground.json", MarkedMaps.Read(Marks, rows), Device);
    }
}
