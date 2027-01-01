// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Races;
using Shvlchck.Races.Tests;
using Shvlchck.Roads;
using Shvlchck.Tests.Shared;

namespace Shvlchck.RaceViews.Tests;

/// <summary>The sums behind the track map and the speed dial. What they look like is tested in <c>Shvlchck.Graphics.Tests</c>.</summary>
public sealed class InstrumentTests
{
    public static TheoryData<string> TrackNames => [.. TestTrack.All.Keys];

    [Theory]
    [MemberData(nameof(TrackNames))]
    public void TheWholeRoadIsOnTheMapAndKeepsItsShape(string name)
    {
        RaceTrack track = TestTrack.All[name].Track;
        TrackMapPlaces places = new(track.Line, TestLooks.Map);
        Assert.Equal(TestLooks.Map.Size, MathF.Max(places.Size.X, places.Size.Y), 0.01f);
        float most = TestLooks.Map.PlayerDotSize / 2f;

        foreach (RoadPlace place in track.Line.Places)
        {
            Vector2 onMap = places.Find(place.Middle);
            Assert.InRange(onMap.X, most, places.Size.X - most);
            Assert.InRange(onMap.Y, most, places.Size.Y - most);
        }

        Vector2 right = places.Find(Vector3.UnitX * 10f) - places.Find(Vector3.Zero);
        Vector2 down = places.Find(Vector3.UnitZ * 10f) - places.Find(Vector3.Zero);
        Assert.True(right.X > 0f && MathF.Abs(right.Y) < 0.001f);
        Assert.Equal(right.X, down.Y, 0.001f);
    }

    /// <summary>It lies across the whole road, a little above it, and can be seen from above.</summary>
    [Theory]
    [MemberData(nameof(TrackNames))]
    public void TheStartLineLiesOnTheRoad(string name)
    {
        RaceTrack track = TestTrack.All[name].Track;
        MeshData line = StartLine.CreateMesh(track, Color.White, Color.Black);
        Vector3[] corners = [.. line.Vertices.ToArray().Select(corner => corner.Position)];
        float halfWidth = track.Checkpoints[0].Place.HalfWidth;

        Assert.Equal(2 * 12 * 6, corners.Length);
        Assert.Equal(corners.Length / 2, line.Vertices.ToArray().Count(corner => corner.Color == Color.White));

        foreach (Vector3 corner in corners)
        {
            RoadPosition position = track.Line.FindNearest(corner);
            Assert.InRange(MathF.Abs(position.ToRight), 0f, halfWidth + 0.05f);
            Assert.InRange(corner.Y - position.Place.Middle.Y, 0.01f, 0.05f);
        }

        for (int first = 0; first < corners.Length; first += 3)
        {
            Assert.True(Vector3.Cross(corners[first + 1] - corners[first], corners[first + 2] - corners[first]).Y > 0f, "A field faces down.");
        }
    }

    [Fact]
    public void TheNeedleGoesFromTheLowerLeftToTheLowerRightAndStaysThere()
    {
        SpeedDialLook look = TestLooks.Dial;
        Assert.Equal(-MathF.Tau / 3f, SpeedDial.GetTurn(look, 0f), 0.001f);
        Assert.Equal(0f, SpeedDial.GetTurn(look, look.MostSpeed / 2f), 0.001f);
        Assert.Equal(MathF.Tau / 3f, SpeedDial.GetTurn(look, look.MostSpeed), 0.001f);
        Assert.Equal(SpeedDial.GetTurn(look, look.MostSpeed), SpeedDial.GetTurn(look, look.MostSpeed * 3f));
    }

    [Theory]
    [InlineData(0, "Reverse")]
    [InlineData(3, "Gear 3")]
    public void TheGearHasItsText(int gear, string expected)
    {
        Assert.Equal(expected, SpeedDial.GetGearText(TestLooks.Dial, gear));
    }

    /// <summary>A window that is narrower than usual makes everything smaller, or the dial would touch the map.</summary>
    [Theory]
    [InlineData(1280, 720, 1f)]
    [InlineData(2560, 1080, 1.5f)]
    [InlineData(640, 1000, 0.5f)]
    public void TheSizesFollowTheWindow(int width, int height, float expected)
    {
        Assert.Equal(expected, WindowScale.Get(new ScreenSize(width, height)), 0.0001f);
    }

    [Fact]
    public void ALineHasSmoothEdgesAndLeavesTheRestEmpty()
    {
        SmoothCanvas canvas = new(20, 10, scale: 2f);
        canvas.AddLine(new Vector2(2.5f, 2.5f), new Vector2(7.5f, 2.5f), thickness: 1.75f);
        Image image = canvas.CreateImage();

        Assert.Equal(1f, image.GetPixel(10, 5).Alpha, 0.01f);
        Assert.Equal(0f, image.GetPixel(10, 0).Alpha);
        Assert.Equal(0f, image.GetPixel(0, 5).Alpha);
        Assert.InRange(image.GetPixel(10, 3).Alpha, 0.1f, 0.9f);
    }

    [Fact]
    public void AShapeMayGoOverTheEdgeOfThePicture()
    {
        SmoothCanvas canvas = new(8, 8, scale: 1f);
        canvas.AddDisc(new Vector2(-1f, 4f), 5f);
        canvas.AddDisc(new Vector2(40f, 40f), 5f);
        Image image = canvas.CreateImage();

        Assert.Equal(1f, image.GetPixel(0, 4).Alpha, 0.01f);
        Assert.Equal(0f, image.GetPixel(7, 4).Alpha);
    }

    [Fact]
    public void TheLimitsInCodeAreThoseOfTheSchema()
    {
        SettingsLimits.AssertSameAsInAFile(TestLooks.Map, look => look.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(TestLooks.Dial, look => look.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(TestLooks.Signs, look => look.ThrowIfWrong());
    }
}
