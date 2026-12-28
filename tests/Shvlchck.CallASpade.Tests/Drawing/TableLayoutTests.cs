// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Drawing;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Moving;
using Shvlchck.Games.CallASpade.Rules;

namespace Shvlchck.CallASpade.Tests.Drawing;

public sealed class TableLayoutTests
{
    private const int HandSize = 4;
    private readonly TableLayout layout = new(TestFiles.Game.Table, TestFiles.Game.Dragging);

    /// <summary>A wide, a usual, a square and a narrow window.</summary>
    public static TheoryData<int, int> Windows => new() { { 2560, 1080 }, { 1280, 720 }, { 900, 900 }, { 720, 1280 } };

    [Theory]
    [MemberData(nameof(Windows))]
    public void EveryCardOfBothHandsCanBeFound(int width, int height)
    {
        ScreenSize screen = new(width, height);

        foreach (Side side in (Side[])[Side.Near, Side.Far])
        {
            for (int index = 0; index < HandSize; index++)
            {
                Vector2 place = GetScreenPlace(layout.GetHandPose(side, index, HandSize).Position, screen);
                Assert.InRange(place.X, 0f, width);
                Assert.InRange(place.Y, 0f, height);
                Assert.Equal(index, layout.FindCardInHand(place, screen, side, HandSize));
                Assert.Null(layout.FindCardInHand(place, screen, side.GetOther(), HandSize));
                Assert.Null(layout.FindHole(place, screen));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Windows))]
    public void EveryHoleCanBeFoundWithItsTreasureAndItsNumbers(int width, int height)
    {
        ScreenSize screen = new(width, height);
        HoleRow holes = TestFiles.Game.Table.Holes;

        for (int hole = 0; hole < Duel.HoleCount; hole++)
        {
            foreach (float z in (float[])[holes.TreasureZ, 0f, holes.NumbersZ])
            {
                Vector2 place = GetScreenPlace(layout.GetHoleCenter(hole) with { Z = z }, screen);
                Assert.Equal(hole, layout.FindHole(place, screen));
                Assert.Null(layout.FindCardInHand(place, screen, Side.Near, HandSize));
            }
        }
    }

    [Fact]
    public void BesideTheHolesIsNoHole()
    {
        ScreenSize screen = new(1280, 720);

        Assert.Null(layout.FindHole(GetScreenPlace(layout.GetDeckPlace(), screen), screen));
        Assert.Null(layout.FindHole(GetScreenPlace(layout.GetPlayedPlace(), screen), screen));
    }

    [Fact]
    public void ACarriedCardIsWhereItShouldBeInThePicture()
    {
        ScreenSize screen = new(1280, 720);
        Vector2 center = new(400f, 300f);

        Pose? pose = layout.FindCarriedPose(center, screen);

        Assert.NotNull(pose);
        Assert.Equal(TestFiles.Game.Dragging.CarryHeight, pose.Value.Position.Y, precision: 3);
        Assert.True(Vector2.Distance(center, GetScreenPlace(pose.Value.Position, screen)) < 0.5f);
    }

    [Fact]
    public void HoneyIsPiledUp()
    {
        HoneyPlace place = TestFiles.Game.Table.NearHoney;
        Vector3 first = layout.GetHoneyPlace(Side.Near, 0);

        Assert.True(layout.GetHoneyPlace(Side.Near, 1).Y > first.Y);
        Assert.Equal(first + new Vector3(place.Spacing, 0f, 0f), layout.GetHoneyPlace(Side.Near, place.PileHeight));
        Assert.Equal(first + new Vector3(0f, 0f, place.Spacing), layout.GetHoneyPlace(Side.Near, place.PileHeight * place.PilesInRow));
    }

    private Vector2 GetScreenPlace(Vector3 place, ScreenSize screen)
    {
        return layout.Camera.WorldToScreen(place, screen) ?? throw new InvalidOperationException("The place is behind the camera.");
    }
}
