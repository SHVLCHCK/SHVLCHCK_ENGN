// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Breaking;

namespace Shvlchck.Graphics.Tests;

/// <summary>Breaks sprites and meshes into pieces, with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class BreakingDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    public static TheoryData<BreakMaterial> Materials()
    {
        return [.. Enum.GetValues<BreakMaterial>()];
    }

    /// <summary>At the first moment nobody may see that something is broken. An arm that was turned before belongs to it.</summary>
    [Theory]
    [MemberData(nameof(Materials))]
    public void AllPiecesTogetherAreTheWholeFigure(BreakMaterial material)
    {
        BreakPattern pattern = CreatePattern(material);

        foreach (bool hasSmoothEdges in new[] { false, true })
        {
            StartFrame();

            foreach (Sprite sprite in CreateFigure())
            {
                Frame.Draw(sprite);
            }

            byte[] whole = Draw(hasSmoothEdges).Pixels.ToArray();
            StartFrame();

            foreach (Sprite sprite in CreateFigure())
            {
                for (int piece = 0; piece < pattern.Count; piece++)
                {
                    Frame.Draw(new BrokenPiece(pattern, piece) { Center = new Vector3(2f, 1f, 0f) }, sprite);
                }
            }

            Assert.Equal(whole, Draw(hasSmoothEdges).Pixels.ToArray());
        }
    }

    /// <summary>Nothing of the figure may be in two pieces, or in none.</summary>
    [Theory]
    [MemberData(nameof(Materials))]
    public void EveryPlaceBelongsToOnePiece(BreakMaterial material)
    {
        BreakPattern pattern = CreatePattern(material);
        int[] owners = new int[Size * Size];

        for (int piece = 0; piece < pattern.Count; piece++)
        {
            StartFrame();
            Frame.Draw(new BrokenPiece(pattern, piece), new Sprite(White) { Size = pattern.Size });
            Image picture = Draw();

            for (int index = 0; index < owners.Length; index++)
            {
                owners[index] += picture.GetPixel(index % Size, index / Size) == Color.Black ? 0 : 1;
            }
        }

        Assert.Equal(1, owners.Max());
        Assert.Equal((int)(pattern.Size.X * pattern.Size.Y), owners.Sum());
    }

    [Fact]
    public void APieceMovesAndTurnsAroundItsMiddle()
    {
        BreakPattern pattern = CreatePattern(BreakMaterial.Glass);
        int largest = Enumerable.Range(0, pattern.Count).MaxBy(pattern.GetArea);
        Vector2 center = pattern.GetCenter(largest);
        StartFrame();
        Frame.Draw(
            new BrokenPiece(pattern, largest) { Offset = new Vector3(10f - center.X, 5f - center.Y, 0f), Rotation = 2f, Looseness = 1f },
            new Sprite(White) { Size = pattern.Size });
        Image picture = Draw();

        Assert.NotEqual(Color.Black, picture.GetPixel(Middle + 10, Middle - 5));
        Assert.Equal(Color.Black, picture.GetPixel(3, Size - 3));
    }

    /// <summary>A piece that gets smaller stays the same piece, and shrinks toward its middle.</summary>
    [Fact]
    public void APieceCanShrink()
    {
        BreakPattern pattern = CreatePattern(BreakMaterial.Clay);
        int largest = Enumerable.Range(0, pattern.Count).MaxBy(pattern.GetArea);
        int[] counts = [CountPixels(size: 1f), CountPixels(size: 0.5f), CountPixels(size: 0f)];

        Assert.InRange(counts[1], (int)(counts[0] * 0.2f), (int)(counts[0] * 0.3f));
        Assert.Equal(0, counts[2]);

        int CountPixels(float size)
        {
            StartFrame();
            Frame.Draw(new BrokenPiece(pattern, largest) { Size = size }, new Sprite(White) { Size = pattern.Size });
            Image picture = Draw();
            return Enumerable.Range(0, Size * Size).Count(index => picture.GetPixel(index % Size, index / Size) != Color.Black);
        }
    }

    [Fact]
    public void PiecesOfPixelArtKeepWholePixels()
    {
        const int PixelSize = 4;
        SpriteSheet pixels = new(Device.CreateTexture(TestImages.CreatePlain(8, 8, Orange), TextureFilter.Pixelated), pixelsPerUnit: 1f);
        BreakPattern pattern = new();
        pattern.Break(BreakMaterial.Clay, new Vector2(32f), Vector2.Zero, chance: 0.4f);
        Frame.Draw(new BrokenPiece(pattern, 3), new Sprite(pixels) { Size = new Vector2(32f) });
        Image picture = Draw();

        for (int index = 0; index < Size * Size; index++)
        {
            int x = index % Size;
            int y = index / Size;
            Assert.Equal(picture.GetPixel(x - (x % PixelSize), y - (y % PixelSize)), picture.GetPixel(x, y));
        }

        pixels.Texture.Dispose();
    }

    [Theory]
    [MemberData(nameof(Materials))]
    public void AllPiecesOfAMeshTogetherAreTheWholeMesh(BreakMaterial material)
    {
        foreach (MeshData data in new[] { MeshData.CreateBox(new Vector3(24f, 14f, 10f)), MeshData.CreateBall(12f) })
        {
            using Mesh whole = Device.CreateMesh(data);
            using BrokenMesh broken = new(Device, data, material, new Vector3(3f, 2f, 5f), Color.White, chance: 0.6f);
            StartMeshScene();
            Frame.Draw(new MeshInstance(whole, White.Texture) { Tint = Orange });
            Image expected = Draw();
            StartMeshScene();

            for (int piece = 0; piece < broken.Count; piece++)
            {
                Frame.Draw(new MeshInstance(broken.GetMesh(piece), White.Texture) { Position = broken.GetCenter(piece), Tint = Orange });
            }

            PictureAssert.AssertAlike(expected, Draw(), mostDifference: 2);
        }
    }

    [Theory]
    [MemberData(nameof(Materials))]
    public void ThePiecesOfAMeshAreClosedAndHaveTheSameSizeTogether(BreakMaterial material)
    {
        foreach (MeshData data in new[] { MeshData.CreateBox(new Vector3(2f, 1f, 0.8f)), MeshData.CreateBall(0.7f, sides: 16) })
        {
            SolidSeeds seeds = SolidSeeds.Place(data, material, new Vector3(0.2f, 0.1f, 0.4f), chance: 0.3f, mostPieces: 20);
            CutPiece[] pieces = MeshCutter.Cut(data, seeds, Color.White);

            Assert.InRange(pieces.Length, 2, 20);
            Assert.Equal(FindVolume(data), pieces.Sum(piece => (double)piece.Volume), 0.00001);

            foreach (CutPiece piece in pieces)
            {
                // The sides of something closed cancel each other out. A missing one would leave a hole.
                Assert.InRange(FindSumOfSides(piece.Data).Length(), 0f, 0.0001f);
                Assert.Equal(piece.Volume, FindVolume(piece.Data), 0.00001);
            }
        }
    }

    [Fact]
    public void ThePiecesOfGlassAreSmallestAtTheHit()
    {
        BreakPattern pattern = new();
        pattern.Break(BreakMaterial.Glass, new Vector2(2f, 2f), new Vector2(-0.6f, 0.5f), chance: 0.2f, BreakPattern.MostPieces);
        int[] byDistance = [.. Enumerable.Range(0, pattern.Count).OrderBy(piece => Vector2.Distance(pattern.GetCenter(piece), pattern.Hit))];
        int half = byDistance.Length / 2;

        Assert.True(byDistance[..half].Average(pattern.GetArea) < byDistance[half..].Average(pattern.GetArea) * 0.7f);
    }

    [Theory]
    [MemberData(nameof(Materials))]
    public void TheSameNumbersGiveTheSamePieces(BreakMaterial material)
    {
        BreakPattern first = CreatePattern(material);
        BreakPattern second = CreatePattern(material);
        second.Break(material, new Vector2(3f), Vector2.One, chance: 0.9f);
        second.Break(material, first.Size, first.Hit, first.Chance);

        Assert.Equal(first.Seeds.ToArray(), second.Seeds.ToArray());
        Assert.Equal(first.Size.X * first.Size.Y, Enumerable.Range(0, first.Count).Sum(first.GetArea), 0.01f);
        second.Break(material, first.Size, first.Hit, first.Chance + 0.1f);
        Assert.NotEqual(first.Seeds.ToArray(), second.Seeds.ToArray());
    }

    [Fact]
    public void BreakingAndDrawingPiecesMakesNoGarbage()
    {
        long without = MeasureGarbage();
        BreakPattern pattern = CreatePattern(BreakMaterial.Earth);

        for (int piece = 0; piece < pattern.Count; piece++)
        {
            Frame.Draw(new BrokenPiece(pattern, piece) { Offset = new Vector3(piece, 0f, 0f) }, new Sprite(White) { Size = pattern.Size });
        }

        Assert.Equal(without, MeasureGarbage());
        long before = GC.GetAllocatedBytesForCurrentThread();
        pattern.Break(BreakMaterial.Glass, new Vector2(2f), Vector2.Zero, chance: 0.5f);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void WrongNumbersAreFoundAtOnce()
    {
        BreakPattern pattern = new();
        Assert.ThrowsAny<ArgumentException>(() => pattern.Break(BreakMaterial.Glass, Vector2.Zero, Vector2.Zero, chance: 0f));
        Assert.ThrowsAny<ArgumentException>(() => pattern.Break(BreakMaterial.Glass, Vector2.One, Vector2.Zero, chance: 0f, mostPieces: 1));
        Assert.ThrowsAny<ArgumentException>(() => pattern.Break(BreakMaterial.Glass, Vector2.One, Vector2.Zero, chance: 0f, mostPieces: 33));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(new BrokenPiece(pattern, 0), new Sprite(White)));

        // A single triangle has no inside.
        MeshVertex[] corners = [new(Vector3.Zero, default, Color.White), new(Vector3.UnitX, default, Color.White), new(Vector3.UnitY, default, Color.White)];
        MeshData flat = new(corners, [0, 1, 2]);
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new BrokenMesh(Device, flat, BreakMaterial.Clay, Vector3.Zero, Color.White));
        Assert.Contains("closed mesh", exception.Message);
    }

    /// <summary>A long brick in 2D once had only four of them, which looked like nothing much.</summary>
    [Fact]
    public void MetalBreaksIntoManyPlates()
    {
        BreakPattern pattern = new();
        pattern.Break(BreakMaterial.Metal, new Vector2(1.1f, 0.5f), Vector2.Zero, chance: 0.35f, mostPieces: 14);
        Assert.InRange(pattern.Count, 8, 14);
    }

    private static BreakPattern CreatePattern(BreakMaterial material)
    {
        BreakPattern pattern = new();
        pattern.Break(material, new Vector2(30f, 40f), new Vector2(5f, 8f), chance: 0.35f);
        return pattern;
    }

    private static double FindVolume(MeshData data)
    {
        double volume = 0.0;

        for (int first = 0; first < data.Indices.Length; first += 3)
        {
            (Vector3 a, Vector3 b, Vector3 c) = GetTriangle(data, first);
            volume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6.0;
        }

        return volume;
    }

    private static Vector3 FindSumOfSides(MeshData data)
    {
        Vector3 sum = Vector3.Zero;

        for (int first = 0; first < data.Indices.Length; first += 3)
        {
            (Vector3 a, Vector3 b, Vector3 c) = GetTriangle(data, first);
            sum += Vector3.Cross(b - a, c - a);
        }

        return sum;
    }

    private static (Vector3 First, Vector3 Second, Vector3 Third) GetTriangle(MeshData data, int first)
    {
        return (
            data.Vertices[data.Indices[first]].Position,
            data.Vertices[data.Indices[first + 1]].Position,
            data.Vertices[data.Indices[first + 2]].Position);
    }

    private Sprite[] CreateFigure()
    {
        return
        [
            new Sprite(White) { Position = new Vector3(1f, 2f, 0f), Size = new Vector2(20f, 30f), Tint = Orange },
            new Sprite(White) { Position = new Vector3(8f, -3f, 0f), Size = new Vector2(6f, 18f), Rotation = 0.7f, Tint = Red, Layer = 1 },
        ];
    }

    private void StartMeshScene()
    {
        StartFrame(CameraView.Perspective);
        Camera camera = new() { View = CameraView.Perspective };
        camera.LookFrom(new Vector3(15f, 20f, 50f), Vector3.Zero);
        Frame.UseCamera(camera);
        Frame.UseLight(new Light { Direction = new Vector3(-0.5f, -1f, -0.7f), HasShadows = false });
    }
}
