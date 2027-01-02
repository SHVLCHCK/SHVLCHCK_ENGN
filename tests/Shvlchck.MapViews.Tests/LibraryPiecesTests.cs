// 270101_code
// 270101_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.MapViews.Tests;

/// <summary>Reads files for maps that name pictures of the library instead of numbers.</summary>
public sealed class LibraryPiecesTests : IDisposable
{
    private const string Ground = "\"groundPieces\": \"pictures/village-ground/village-ground.json\"";
    private const string SideGround = "\"groundPieces\": \"pictures/side-ground/side-ground.json\"";

    private static readonly string Library = Path.Combine(SavedSchema.FindRepository(), "editors/IMGEDTR/src/data/pictures");

    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AGroundOfTheLibraryNeedsNoNumbers()
    {
        MapGroundParts parts = ReadFromAbove(Ground);

        Assert.Equal("pictures/village-ground/village-ground.png", parts.Picture);
        Assert.Equal((8, 4), (parts.GroundTiles, parts.PatternTiles));
        Assert.Equal(new PatternPlace { X = 0, Y = 1552 }, parts.WallTop);
        Assert.Equal(new PatternPlace { X = 0, Y = 1684 }, parts.WallFront);
        Assert.Equal(["path", "soft-ground", "water"], parts.LaidGrounds.Keys.Order());
        Assert.Empty(parts.Things);
        Assert.False(parts.IsSmooth);
    }

    /// <summary>A cartoon ground has larger tiles, and keeps its patterns apart, because smooth drawing mixes pixels that are beside each other.</summary>
    [Fact]
    public void ACartoonGroundIsSmoothAndKeepsItsPatternsApart()
    {
        MapGroundParts parts = ReadFromAbove("\"isSmooth\": true, \"groundPieces\": \"pictures/cartoon-village-ground/cartoon-village-ground.json\"", pixelsPerTile: 96);

        Assert.True(parts.IsSmooth);
        Assert.Equal((8, 4), (parts.GroundTiles, parts.PatternTiles));
        Assert.Equal(["path", "soft-ground", "water"], parts.LaidGrounds.Keys.Order());
        Assert.All(parts.LaidGrounds.Values.Append(parts.WallTop).Append(parts.WallFront), place => Assert.Equal(16, place.Gap));
    }

    [Fact]
    public void AThingKnowsHowManyTilesItCovers()
    {
        MapThing house = ReadFromAbove(Ground, "\"house\": { \"file\": \"pictures/red-house/red-house.json\" }").Things["house"];

        Assert.Equal("pictures/red-house/red-house.png", house.Picture);
        Assert.Equal(5, house.TilesWide);
        Assert.False(house.IsFlat);
    }

    /// <summary>No piece is missing, so a fence of the library never falls back to the usual one.</summary>
    [Fact]
    public void AFenceOfTheLibraryJoinsWithAllItsPieces()
    {
        const string Fence = "pictures/wooden-fence/wooden-fence.json";
        MapGroundParts parts = ReadFromAbove(
            Ground,
            $$"""
            "fence": { "file": "{{Fence}}", "joins": ["gate"] },
            "gate": { "file": "{{Fence}}", "piece": "gate-open", "fromSide": "gate-side-open" }
            """);

        Assert.Equal(["gate"], parts.Fences["fence"].Joins);
        Assert.Equal(MapFences.AllNames.Order(), parts.Fences["fence"].Pieces.Keys.Order());
        MapFences fences = new(parts.Things, parts.Fences, "ground.json", new[,] { { "fence", "gate", "fence" } }, (_, _) => false);
        PicturePiecesFile file = ReadPieces(Fence);
        Assert.Equal(file.Pieces["up"].X, fences.FindThing("fence", 0, 0).Part.X);
        Assert.Equal(file.Pieces["gate-side-open"].X, fences.FindThing("gate", 0, 1).Part.X);
        Assert.Equal(file.Pieces["gate-side-open"].Y, fences.FindThing("gate", 0, 1).Part.Y);
    }

    [Theory]
    [InlineData(Ground + ", \"groundTiles\": 8", "", "'groundPieces' already says where the ground is. Remove 'groundTiles'")]
    [InlineData("\"groundPicture\": \"pictures/well/well.png\"", "", "'groundTiles', 'patternTiles', 'ground', 'wallTop', 'wallFront' is missing")]
    [InlineData(Ground, "\"well\": { \"file\": \"pictures/well/well.json\", \"joins\": [] }", "'pieces.well' has 'joins', but pictures/well/well.json is no fence")]
    [InlineData(Ground, "\"chest\": { \"file\": \"pictures/chest/chest.json\" }", "has several pieces, so say which one. It has these: shut")]
    [InlineData(Ground, "\"chest\": { \"file\": \"pictures/cartoon-chest/cartoon-chest.json\", \"piece\": \"shut\" }", "does not belong on a map")]
    [InlineData(
        Ground + ", \"things\": { \"well\": { \"part\": { \"x\": 0, \"y\": 0, \"width\": 1, \"height\": 1 }, \"below\": 0, \"isFlat\": false } }",
        "",
        "'things.well' has no picture")]
    [InlineData(
        Ground + ", \"thingPicture\": \"pictures/well/well.png\", \"things\": { \"well\": { \"part\": { \"x\": 0, \"y\": 0, \"width\": 1, \"height\": 1 }, \"below\": 0, \"isFlat\": false } }",
        "\"well\": { \"file\": \"pictures/well/well.json\" }",
        "'things' and 'pieces' both have 'well'")]
    public void AMistakeIsExplained(string values, string pieces, string message)
    {
        Assert.Contains(message, Assert.Throws<ShvlchckException>(() => ReadFromAbove(values, pieces)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PicturesOfAnotherSizeAreExplained()
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => ReadFromAbove(Ground, pixelsPerTile: 16));

        Assert.Contains("is for tiles of 32 pixels, and 'pixelsPerTile' is 16 here", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AGroundFromTheSideHasEveryShape()
    {
        SideGroundParts parts = ReadFromTheSide(SideGround);

        Assert.Equal(Enum.GetValues<TileShape>().Where(shape => shape != TileShape.Empty), parts.Shapes.Keys.Order());
        Assert.NotNull(parts.Shapes[TileShape.Solid].Top);
        Assert.Null(parts.Shapes[TileShape.Ledge].Top);
        Assert.Equal(24, parts.Right.Left);
        Assert.Equal(-4, parts.TopLeftEnd.Left);
    }

    /// <summary>The mark of a thing is on an empty tile. A tree stands on the tile below, and a vine hangs from the one above.</summary>
    [Fact]
    public void ThingsFromTheSideStandOrHang()
    {
        SideGroundParts parts = ReadFromTheSide(
            SideGround, """ "tree": { "file": "pictures/side-tree/side-tree.json" }, "vine": { "file": "pictures/side-vine/side-vine.json" } """);

        Assert.Equal(144 - 32, parts.Things["tree"].Piece.Top);
        Assert.Equal(4 + 32, parts.Things["vine"].Piece.Top);
        Assert.Equal("pictures/side-vine/side-vine.png", parts.Things["vine"].Picture);
    }

    private static PicturePiecesFile ReadPieces(string name)
    {
        using GameData data = GameData.OpenFolder(Path.GetDirectoryName(Library)!);
        return data.Read(name, PicturePiecesFile.Format);
    }

    private MapGroundParts ReadFromAbove(string values, string pieces = "", int pixelsPerTile = 32)
    {
        return MapGroundParts.Read(CreateData(values, pieces, pixelsPerTile), "ground.json");
    }

    private SideGroundParts ReadFromTheSide(string values, string pieces = "")
    {
        return SideGroundParts.Read(CreateData(values, pieces, pixelsPerTile: 32), "ground.json");
    }

    /// <summary>Makes a game with a few pictures of the library.</summary>
    private GameData CreateData(string values, string pieces, int pixelsPerTile)
    {
        string[] pictures =
            ["village-ground", "red-house", "wooden-fence", "well", "chest", "cartoon-chest", "side-ground", "side-tree", "side-vine", "cartoon-village-ground"];

        foreach (string picture in pictures)
        {
            Directory.CreateDirectory(folder.PathTo("pictures", picture));

            foreach (string ending in new[] { ".png", ".json" })
            {
                File.Copy(Path.Combine(Library, picture, picture + ending), folder.PathTo("pictures", picture, picture + ending));
            }
        }

        File.WriteAllText(
            folder.PathTo("ground.json"),
            $$"""{ "formatVersion": 1, "pixelsPerTile": {{pixelsPerTile}}, {{values}}, "pieces": { {{pieces}} } }""");
        return GameData.OpenFolder(folder.FullPath);
    }
}
