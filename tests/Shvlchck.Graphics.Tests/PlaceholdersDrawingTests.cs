// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Placeholders;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws stand-ins with the real graphics card. The tests of Common Ground draw all the others.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class PlaceholdersDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const int StepsPerSecond = 60;
    private static readonly string CommonGround = Path.Combine(SavedSchema.FindRepository(), "games/Spaces/src/data");

    private readonly TemporaryFolder folder = new();

    public override void Dispose()
    {
        folder.Dispose();
        base.Dispose();
    }

    /// <summary>When a record for a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (BlocksLook.Format.CreateSchema(), "schemas/placeholder-blocks.schema.json"),
            (CardsLook.Format.CreateSchema(), "schemas/placeholder-cards.schema.json"),
            (RoomsLook.Format.CreateSchema(), "schemas/placeholder-rooms.schema.json"),
            (WorldsLook.Format.CreateSchema(), "schemas/placeholder-worlds.schema.json"));
    }

    [Fact]
    public void ABlockStandsOnItsFeetWithAMarkWhereItFaces()
    {
        using GameData data = GameData.OpenFolder(CommonGround);
        BlockPainter blocks = new PlaceholderPainters(data, Device, StepsPerSecond).Blocks;

        // One tile is 16 pixels here, and the middle of the block is in the middle of the picture.
        Frame.UseCamera(new Camera { Target = new Vector3(0f, 1f, 0f), ViewHeight = 4f });
        blocks.DrawBlock(Frame, feet: Vector2.Zero, size: new Vector2(2f, 2f), Red, direction: Vector2.UnitX);
        Image picture = Draw();

        Assert.Equal(Red, picture.GetPixel(Middle - 14, Middle + 14));
        Assert.NotEqual(Red, picture.GetPixel(Middle - 14, Middle + 18));

        // The mark is a thin line from the middle of the right side toward the middle of the block.
        Assert.Equal(blocks.Look.Mark, picture.GetPixel(Middle + 10, Middle));
        Assert.Equal(Red, picture.GetPixel(Middle + 10, Middle - 5));
        Assert.Equal(Red, picture.GetPixel(Middle - 10, Middle));
    }

    /// <summary>A game without rooms in 3D has no file for them, and only hears about that when it needs one.</summary>
    [Fact]
    public void EachPainterReadsItsFileAtItsFirstUse()
    {
        File.Copy(Path.Combine(CommonGround, BlocksLook.FileName), folder.PathTo(BlocksLook.FileName));
        using GameData data = GameData.OpenFolder(folder.FullPath);
        PlaceholderPainters painters = new(data, Device, StepsPerSecond);

        Assert.Same(painters.Blocks, painters.Blocks);

        ShvlchckException missing = Assert.Throws<ShvlchckException>(() => painters.Rooms);
        Assert.Contains(RoomsLook.FileName, missing.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AWallOfAMapHasItsOwnColor()
    {
        using GameData data = GameData.OpenFolder(CommonGround);
        BlockPainter blocks = new PlaceholderPainters(data, Device, StepsPerSecond).Blocks;
        TileMap map = new(MapDrawing.ReadShapes(["#."]));
        Frame.UseCamera(new Camera { Target = new Vector3(1f, 0.5f, 0f), ViewHeight = 2f });

        blocks.DrawMap(Frame, map);
        Image picture = Draw();

        Assert.Equal(blocks.Look.Wall, picture.GetPixel(Middle - 16, Middle));
        Assert.Equal(blocks.Look.Floor, picture.GetPixel(Middle + 16, Middle));
        Assert.Equal(blocks.Look.Outside, picture.GetPixel(Middle, 2));
    }
}
