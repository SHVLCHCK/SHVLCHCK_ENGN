// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.CartoonArt;
using Shvlchck.CartoonArt.Maps;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Drawing;
using Shvlchck.TileMaps;

namespace Shvlchck.PictureLibrary.Tests;

/// <summary>Looks at the cartoons for a map seen from above, and at what draws them.</summary>
public sealed class CartoonsFromAboveTests
{
    private const int Tile = CartoonMapView.PixelsPerTile;

    /// <summary>A few pixels may differ, where a line between two stones is just at the border.</summary>
    private const float MostDifferent = 0.06f;

    public static TheoryData<string> Rows { get; } = ["cartoon-hedge", "cartoon-high-wall", "cartoon-low-wall", "cartoon-wooden-fence"];

    public static TheoryData<string> Marks { get; } = ["path", "soft-ground", "water", "wall-top"];

    /// <summary>Maps draw all of them with the same numbers, so a house, a lamp and a ground always fit together.</summary>
    [Fact]
    public void AllHaveTheSameScale()
    {
        Assert.All(
            RealLibrary.Shelf.Pictures.Where(picture => picture.Card.Recipe is PictureRecipe.CartoonMapThings or PictureRecipe.CartoonMapGround),
            picture => Assert.Equal(Tile, ReadPieces(picture.Name).PixelsPerTile));
    }

    /// <summary>The last pixels of a piece and the first ones of the next are beside each other on a map.</summary>
    [Theory]
    [MemberData(nameof(Rows))]
    public void NeighborsInARowFitAtTheBorder(string name)
    {
        PicturePiecesFile file = ReadPieces(name);
        Image sheet = ReadSheet(name);

        foreach (PicturePiece left in FindPieces(file, "right"))
        {
            foreach (PicturePiece right in FindPieces(file, "left"))
            {
                Assert.True(
                    FindDifferent(sheet, left, right) <= MostDifferent,
                    $"{name}: the piece at {left.X}, {left.Y} does not go on in the one at {right.X}, {right.Y}.");
            }
        }
    }

    /// <summary>Three tiles that go up, drawn from the back to the front as a map does it, have no hole between them.</summary>
    [Theory]
    [MemberData(nameof(Rows))]
    public void NeighborsBehindEachOtherHaveNoHoleBetweenThem(string name)
    {
        PicturePiece piece = ReadPieces(name).Pieces["up-down"];
        Image sheet = ReadSheet(name);
        Image column = new(piece.Width, piece.Height + (2 * Tile));

        for (int tile = 0; tile < 3; tile++)
        {
            Images.Cover(column, Images.Cut(sheet, new ImageArea(piece.X, piece.Y, piece.Width, piece.Height)), 0, tile * Tile);
        }

        int middle = piece.Width / 2;
        Assert.All(Enumerable.Range(Tile, Tile), y => Assert.Equal(1f, column.GetPixel(middle, y).Alpha, tolerance: 0.01f));
    }

    /// <summary>A pattern is beside itself, so its left side goes on where its right side ends. So do its upper and its lower side.</summary>
    [Theory]
    [MemberData(nameof(Marks))]
    public void TheInsideOfAGroundRepeatsWithoutASeam(string mark)
    {
        PicturePiece ground = ReadPieces("cartoon-village-ground").Pieces[mark];
        Image sheet = ReadSheet("cartoon-village-ground");
        (int right, int bottom) = (ground.X + ground.Width - 1, ground.Y + ground.Height - 1);

        Assert.True(CountDifferent(ground.Height, y => (sheet.GetPixel(right, ground.Y + y), sheet.GetPixel(ground.X, ground.Y + y))) <= MostDifferent);
        Assert.True(CountDifferent(ground.Width, x => (sheet.GetPixel(ground.X + x, bottom), sheet.GetPixel(ground.X + x, ground.Y))) <= MostDifferent);
    }

    /// <summary>An edge goes on from one tile to the next, and from a straight part into both kinds of corner.</summary>
    [Fact]
    public void TheEdgesOfAGroundMeetWhereQuartersTouch()
    {
        const int PatternSize = 4 * Tile;
        QuarterEdge edge = new(CreateEdge(), seed: 3, PatternSize);

        // The upper edge of a tile: a quarter in the middle of a row beside one where the row ends.
        float levelAtMiddle = edge.Find(QuarterCase.LevelEdge, new Vector2(Tile + (Tile / 2f) + 0.01f, 10f)).Depth;
        float cornerAtMiddle = edge.Find(QuarterCase.OuterCorner, new Vector2(Tile + (Tile / 2f) - 0.01f, 10f)).Depth;
        Assert.Equal(levelAtMiddle, cornerAtMiddle, tolerance: 0.1f);

        // Just beside the border of the pattern, it is the same as at its other side.
        float first = edge.Find(QuarterCase.LevelEdge, new Vector2(0.01f, 10f)).Depth;
        float last = edge.Find(QuarterCase.LevelEdge, new Vector2(PatternSize - 0.01f, 10f)).Depth;
        Assert.Equal(first, last, tolerance: 0.1f);
        Assert.True(edge.Find(QuarterCase.Inside, new Vector2(1f, 1f)).Depth > PatternSize);
    }

    /// <summary>The copies of the left one of two go the other way, like everything else in a mirror.</summary>
    [Fact]
    public void CopiesOfAMirroredPartAreMirroredToo()
    {
        CartoonPart part = new()
        {
            Color = "wood",
            Balls = [new CartoonBall { At = [0f, 0f, 10f], Size = [1f, 1f, 1f] }],
            Copies = new CartoonCopies { Rows = [new CartoonCopyRow { Count = 3, Step = [1f, 2f, 5f] }], UnevenPlace = [0.5f, 0.5f, 0.5f] },
        };
        CartoonColor color = new() { Dark = Color.Black, Middle = Color.White, Light = Color.White };
        CartoonPartBuilder builder = new(new CartoonColorsFile { Colors = new Dictionary<string, CartoonColor> { ["wood"] = color } }, staysWhole: false);

        Vector3[] right = [.. builder.Create("post", part).Select(copy => copy.Shape.Bounds.Center)];
        Vector3[] left = [.. builder.Create("post", part, isOnLeft: true).Select(copy => copy.Shape.Bounds.Center)];

        Assert.Equal(3, right.Length);
        Assert.All(right.Zip(left), pair => Assert.True(Vector3.Distance(pair.First with { Z = -pair.First.Z }, pair.Second) < 0.01f));
    }

    private static CartoonGroundEdge CreateEdge()
    {
        return new CartoonGroundEdge
        {
            LineColor = "edge", LineWidth = 3f, Inset = 8f, Unevenness = 2f, Roundness = 20f, Rim = 4f, RimTone = CartoonTone.Dark,
        };
    }

    private static IEnumerable<PicturePiece> FindPieces(PicturePiecesFile file, string side)
    {
        return file.Pieces.Where(piece => piece.Key.Split('-').Contains(side) && !piece.Key.StartsWith("gate", StringComparison.Ordinal)).Select(piece => piece.Value);
    }

    /// <summary>Gives the share of the pixels at the right border of a tile that look other than those at the left border of the next one.</summary>
    private static float FindDifferent(Image sheet, PicturePiece left, PicturePiece right)
    {
        // Pieces can be wider than their tile, and all of them stand on the lower edge of it.
        int atRight = left.X + ((left.Width + Tile) / 2) - 1;
        int atLeft = right.X + ((right.Width - Tile) / 2);
        int above = Math.Min(left.Height - left.Below!.Value, right.Height - right.Below!.Value);
        int leftGround = left.Y + left.Height - left.Below.Value;
        int rightGround = right.Y + right.Height - right.Below.Value;
        return CountDifferent(above, up => (sheet.GetPixel(atRight, leftGround - 1 - up), sheet.GetPixel(atLeft, rightGround - 1 - up)));
    }

    private static float CountDifferent(int count, Func<int, (Color First, Color Second)> getPair)
    {
        return Enumerable.Range(0, count).Select(getPair).Count(pair => !AreAlike(pair.First, pair.Second)) / (float)count;
    }

    private static bool AreAlike(Color first, Color second)
    {
        const float Most = 0.35f;
        return MathF.Abs(first.Alpha - second.Alpha) < Most
            && MathF.Abs((first.Red * first.Alpha) - (second.Red * second.Alpha)) < Most
            && MathF.Abs((first.Green * first.Alpha) - (second.Green * second.Alpha)) < Most
            && MathF.Abs((first.Blue * first.Alpha) - (second.Blue * second.Alpha)) < Most;
    }

    private static PicturePiecesFile ReadPieces(string name)
    {
        using GameData data = GameData.OpenFolder(RealLibrary.Folder);
        return data.Read(LibraryPictures.GetPath(name, $"{name}.json"), PicturePiecesFile.Format);
    }

    private static Image ReadSheet(string name)
    {
        return RealLibrary.LoadImage(Path.Combine(RealLibrary.Folder, LibraryPictures.GetPath(name, $"{name}.png")));
    }
}
