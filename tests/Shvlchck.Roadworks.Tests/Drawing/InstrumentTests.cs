// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Drawing.Instruments;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Graphics;
using Shvlchck.Roadworks.Tests.Racing;

namespace Shvlchck.Roadworks.Tests.Drawing;

/// <summary>The speed display, the map of the track, and the list after a race.</summary>
public sealed class InstrumentTests
{
    public static TheoryData<string> TrackNames => RaceLab.TrackNames;

    [Fact]
    public void TheNeedleGoesFromTheLowerLeftToTheLowerRight()
    {
        DialSettings dial = TestFiles.Game.Hud.Dial;

        Assert.Equal(-SpeedDial.GetAngle(dial, dial.MostSpeed), SpeedDial.GetAngle(dial, 0f), 0.001f);
        Assert.Equal(0f, SpeedDial.GetAngle(dial, dial.MostSpeed / 2f), 0.001f);
        Assert.InRange(SpeedDial.GetAngle(dial, dial.MostSpeed), MathF.PI / 2f, MathF.PI);
        Assert.Equal(SpeedDial.GetAngle(dial, dial.MostSpeed), SpeedDial.GetAngle(dial, dial.MostSpeed * 3f));
    }

    /// <summary>The car's highest gear must not end far beyond the last mark, or the needle would stand still.</summary>
    [Fact]
    public void TheDialShowsEverySpeedOfTheCar()
    {
        float topSpeed = TestFiles.Game.Car.Engine.Gears[^1].TopSpeed * TestFiles.Game.Hud.SpeedPerMeter;

        Assert.InRange(TestFiles.Game.Hud.Dial.MostSpeed, topSpeed * 0.9f, topSpeed * 1.3f);
    }

    [Theory]
    [MemberData(nameof(TrackNames))]
    public void TheWholeRoadIsOnTheMapAndNotDistorted(string fileName)
    {
        Track track = RaceLab.Tracks[fileName];
        TrackMapSettings settings = TestFiles.Game.Hud.Map;
        TrackMapLayout layout = new(track.Line, settings);
        Assert.Equal(settings.Size, MathF.Max(layout.Size.X, layout.Size.Y), 0.01f);

        foreach (RoadPlace place in track.Line.Places)
        {
            Vector2 onMap = layout.GetPlace(place.Middle);
            Assert.InRange(onMap.X, settings.RoadWidth / 2f, layout.Size.X - (settings.RoadWidth / 2f));
            Assert.InRange(onMap.Y, settings.RoadWidth / 2f, layout.Size.Y - (settings.RoadWidth / 2f));
        }

        Vector3 middle = track.Line.Places[0].Middle;
        Vector2 right = layout.GetPlace(middle + (Vector3.UnitX * 10f)) - layout.GetPlace(middle);
        Vector2 down = layout.GetPlace(middle + (Vector3.UnitZ * 10f)) - layout.GetPlace(middle);
        Assert.True(right.X > 0f && right.Y == 0f);
        Assert.Equal(right.X, down.Y, 0.001f);
    }

    [Fact]
    public void ALineHasSmoothEdgesAndLeavesTheRestEmpty()
    {
        ShapeCanvas canvas = new(20, 10);
        canvas.AddLine(new Vector2(5f, 5f), new Vector2(15f, 5f), thickness: 4f);

        Image image = canvas.CreateImage();

        Assert.Equal(1f, image.GetPixel(10, 5).Alpha, 0.01f);
        Assert.Equal(0f, image.GetPixel(10, 0).Alpha);
        Assert.Equal(0f, image.GetPixel(0, 5).Alpha);
        Assert.InRange(image.GetPixel(2, 5).Alpha + image.GetPixel(3, 3).Alpha, 0.1f, 1.9f);
    }

    [Fact]
    public void AShapeMayGoOverTheEdgeOfThePicture()
    {
        ShapeCanvas canvas = new(8, 8);

        canvas.AddDisc(new Vector2(-1f, 4f), 5f);

        Image image = canvas.CreateImage();
        Assert.Equal(1f, image.GetPixel(0, 4).Alpha, 0.01f);
        Assert.Equal(0f, image.GetPixel(7, 4).Alpha);
    }

    /// <summary>In a narrow window the keys on the left would run into the place on the right.</summary>
    [Theory]
    [InlineData(1280, 720, 720f)]
    [InlineData(2560, 1080, 1080f)]
    [InlineData(720, 1000, 405f)]
    public void TextIsSmallerInANarrowWindow(int width, int height, float textHeight)
    {
        Assert.Equal(textHeight, HudFile.GetTextHeight(new ScreenSize(width, height)), 0.01f);
    }

    /// <summary>The list after a race has to end above the menu, however many drivers there are.</summary>
    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(12)]
    public void TheListAfterARaceEndsAboveTheMenu(int racers)
    {
        MenusFile menus = TestFiles.Game.Menus;

        float height = ResultRow.GetHeight(menus.ResultList, menus.Results.ItemsTop, racers);

        Assert.InRange(height, 1f, menus.ResultList.RowHeight);
        Assert.True(menus.ResultList.Top + (height * racers) <= menus.Results.ItemsTop);
    }
}
