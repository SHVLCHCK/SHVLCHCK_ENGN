// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>The pieces of a band, above all where it turns sharply.</summary>
public sealed class RibbonTests
{
    private const float Width = 2f;

    private readonly Frame frame = FakeGraphics.CreateFrame();

    public static TheoryData<int, bool> Turns
    {
        get
        {
            TheoryData<int, bool> turns = [];

            foreach (int degrees in (int[])[0, 10, 45, 59, 61, 90, 120, 150, 175, 180, -30, -90, -135, -179])
            {
                turns.Add(degrees, false);
                turns.Add(degrees, true);
            }

            return turns;
        }
    }

    [Theory]
    [MemberData(nameof(Turns))]
    public void NoTurnHasAGapOrAKink(int degrees, bool isInSpace)
    {
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(degrees));
        Vector3 turn = new(6f, 0f, 0f);
        Vector3 end = turn + (new Vector3(cosine, sine, 0f) * 6f);

        PaintingInstance[] pieces = Draw(isInSpace, Vector3.Zero, turn, end);

        Assert.True(pieces.Length >= 2);
        AssertNeighborsShareTheirCorners(pieces);

        foreach (Vector3 corner in pieces.SelectMany(FindCorners))
        {
            float distance = MathF.Min(FindDistance(corner, Vector3.Zero, turn), FindDistance(corner, turn, end));
            Assert.InRange(distance, 0f, Width / 2f * 1.16f);
        }
    }

    [Fact]
    public void AWayWithManySharpTurnsStaysWhole()
    {
        Vector3[] zigzag = [.. Enumerable.Range(0, 20).Select(index => new Vector3(index * 0.5f, index % 2 * 4f, 0f))];

        AssertNeighborsShareTheirCorners(Draw(isInSpace: false, zigzag));
    }

    [Fact]
    public void ItsEndsAreAsWideAsTheirPoints()
    {
        PaintingInstance[] pieces = Draw(isInSpace: false, Vector3.Zero, new Vector3(5f, 0f, 0f), new Vector3(10f, 1f, 0f));

        Assert.Equal(Width, Vector3.Distance(ToPlace(pieces[0].BottomLeft), ToPlace(pieces[0].TopLeft)), 0.001f);
        Assert.Equal(Width, Vector3.Distance(ToPlace(pieces[^1].BottomRight), ToPlace(pieces[^1].TopRight)), 0.001f);
    }

    [Fact]
    public void PlacesAtTheSameSpotCountOnce()
    {
        Vector3 end = new(5f, 0f, 0f);

        Assert.Single(Draw(isInSpace: false, Vector3.Zero, Vector3.Zero, end, end));
    }

    [Fact]
    public void WithoutAWayThereIsNothing()
    {
        Assert.Empty(Draw(isInSpace: false));
        Assert.Empty(Draw(isInSpace: false, Vector3.One));
        Assert.Empty(Draw(isInSpace: false, Vector3.One, Vector3.One, Vector3.One));
    }

    [Fact]
    public void WrongNumbersAreFoundAtOnce()
    {
        RibbonPoint[] points = [new(Vector3.Zero, 1f, Color.White), new(Vector3.One, -1f, Color.White)];

        Assert.ThrowsAny<ArgumentException>(() => frame.Draw(new Ribbon(), points));
        points[1] = new RibbonPoint(new Vector3(float.NaN), 1f, Color.White);
        Assert.ThrowsAny<ArgumentException>(() => frame.Draw(new Ribbon(), points));
        points[1] = new RibbonPoint(Vector3.One, 1f, Color.White);
        Assert.ThrowsAny<ArgumentException>(() => frame.Draw(new Ribbon { Halo = 2f }, points));
    }

    [Fact]
    public void ABandMakesNoGarbage()
    {
        RibbonPoint[] points = [.. Enumerable.Range(0, 30).Select(index => new RibbonPoint(new Vector3(index, index % 3, 0f), Width, Color.White))];
        DrawOnce();
        long least = long.MaxValue;

        // The runtime sometimes counts something that nobody here made, so one round without garbage is enough.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            DrawOnce();
            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, least);

        void DrawOnce()
        {
            frame.Begin(blend: 1f, new ScreenSize(100, 100));
            frame.Draw(new Ribbon(), points);
        }
    }

    private static void AssertNeighborsShareTheirCorners(PaintingInstance[] pieces)
    {
        for (int index = 1; index < pieces.Length; index++)
        {
            Assert.InRange(Vector3.Distance(ToPlace(pieces[index - 1].BottomRight), ToPlace(pieces[index].BottomLeft)), 0f, 0.001f);
            Assert.InRange(Vector3.Distance(ToPlace(pieces[index - 1].TopRight), ToPlace(pieces[index].TopLeft)), 0f, 0.001f);
        }
    }

    private static IEnumerable<Vector3> FindCorners(PaintingInstance piece)
    {
        return [ToPlace(piece.BottomLeft), ToPlace(piece.BottomRight), ToPlace(piece.TopLeft), ToPlace(piece.TopRight)];
    }

    private static Vector3 ToPlace(Vector4 corner)
    {
        return new Vector3(corner.X, corner.Y, corner.Z);
    }

    /// <summary>Gives how far a place is from a straight way.</summary>
    private static float FindDistance(Vector3 place, Vector3 from, Vector3 to)
    {
        Vector3 way = to - from;
        float share = Math.Clamp(Vector3.Dot(place - from, way) / way.LengthSquared(), 0f, 1f);
        return Vector3.Distance(place, from + (way * share));
    }

    private PaintingInstance[] Draw(bool isInSpace, params Vector3[] way)
    {
        frame.Begin(blend: 1f, new ScreenSize(100, 100));
        Camera camera = new() { ViewHeight = 40f };

        if (isInSpace)
        {
            camera.View = CameraView.Perspective;
            camera.LookFrom(new Vector3(0f, 0f, 400f), Vector3.Zero);
        }

        frame.UseCamera(camera);
        frame.Draw(new Ribbon(), [.. way.Select(place => new RibbonPoint(place, Width, Color.White))]);
        return frame.DrawList.Paintings.ToArray();
    }
}
