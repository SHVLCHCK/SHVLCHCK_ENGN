// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws the pieces of a picture that is red at the left and orange at the right.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class PicturePiecesTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const string Pieces =
        """ "shut": { "x": 0, "y": 0, "width": 8, "height": 16 }, "open": { "x": 8, "y": 0, "width": 4, "height": 8, "columns": 2, "rows": 2 } """;

    private readonly TemporaryFolder folder = new();

    public override void Dispose()
    {
        folder.Dispose();
        base.Dispose();
    }

    /// <summary>When a record of a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((PicturePiecesFile.Format.CreateSchema(), "schemas/picture-pieces.schema.json"));
    }

    [Theory]
    [InlineData("shut", true)]
    [InlineData("open", false)]
    public void EachPieceIsDrawnByItsRole(string role, bool isRed)
    {
        using PicturePieces chest = Load(Pieces);
        Frame.Draw(new Sprite(chest.Sheet) { Region = chest.GetRegion(role), Size = new Vector2(20f) });

        Assert.Equal(isRed, Draw().GetPixel(Middle, Middle).Green < 0.3f);
    }

    [Fact]
    public void AVersionOfAPieceIsFoundByItsPlace()
    {
        using PicturePieces chest = Load(Pieces);

        Assert.Equal(new PixelRegion(12, 8, 4, 8), chest.GetRegion("open", column: 1, row: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => chest.GetRegion("open", column: 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => chest.GetRegion("shut", row: 1));
    }

    [Fact]
    public void TheGapBetweenVersionsIsLeftOut()
    {
        using PicturePieces chest = Load(""" "open": { "x": 1, "y": 0, "width": 4, "height": 8, "columns": 2, "gap": 7 } """);

        Assert.Equal(new PixelRegion(12, 0, 4, 8), chest.GetRegion("open", column: 1));
        Assert.Contains("reaches outside", Assert.Throws<ShvlchckException>(
            () => Load(""" "open": { "x": 2, "y": 0, "width": 4, "height": 8, "columns": 2, "gap": 7 } """)).Message);
    }

    [Fact]
    public void AnUnknownPieceOrNoneLeadsToThoseThereAre()
    {
        using PicturePieces chest = Load(Pieces);

        Assert.Contains("has no piece 'ajar'. It has these: shut, open.", Assert.Throws<ShvlchckException>(() => chest.GetRegion("ajar")).Message);
        Assert.Contains("several pieces, so say which one", Assert.Throws<ShvlchckException>(() => chest.GetRegion()).Message);
    }

    [Fact]
    public void TheOnlyPieceNeedsNoRole()
    {
        using PicturePieces one = Load(""" "left": { "x": 0, "y": 0, "width": 8, "height": 16 } """);

        Assert.Equal(new PixelRegion(0, 0, 8, 16), one.GetRegion());
    }

    [Fact]
    public void APieceOutsideOfThePictureIsExplained()
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(
            () => Load(""" "shut": { "x": 10, "y": 0, "width": 4, "height": 4, "columns": 2 } """));

        Assert.Contains("SHV2007", mistake.Message);
        Assert.Contains("'pieces.shut' reaches outside of chest.png, which is 16 x 16 pixels", mistake.Message);
    }

    [Fact]
    public void AStandingSpriteCanShowOnlyAPiece()
    {
        using PicturePieces chest = Load(Pieces);
        Camera camera = new() { ViewHeight = 10f };

        Sprite standing = Sprite.CreateStanding(chest.Sheet, Vector3.Zero, height: 2f, camera, new ScreenSize(64, 64), chest.GetRegion("shut"));

        Assert.Equal(chest.GetRegion("shut"), standing.Region);
        Assert.Equal(1f, standing.Size!.Value.X, 0.001f);
    }

    private PicturePieces Load(string pieces)
    {
        Image picture = new(16, 16);

        for (int pixel = 0; pixel < 256; pixel++)
        {
            picture.SetPixel(pixel % 16, pixel / 16, pixel % 16 < 8 ? Red : Orange);
        }

        picture.SavePng(folder.PathTo("chest.png"));
        File.WriteAllText(folder.PathTo("chest.json"), $$"""{ "formatVersion": 1, "picture": "chest.png", "pieces": { {{pieces}} } }""");
        return PicturePieces.Load(GameData.OpenFolder(folder.FullPath), "chest.json", Device);
    }
}
