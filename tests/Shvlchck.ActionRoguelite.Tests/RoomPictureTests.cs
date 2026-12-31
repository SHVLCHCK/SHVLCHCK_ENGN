// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests;

/// <summary>Draws real rooms and the map of a night, and compares them with pictures that a person has checked.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class RoomPictureTests
{
    private const string FirstRoom = "first";
    private const string GoBehindThePillar = "hold move-up for 55 steps\nhold move-right for 41 steps\nhold move-down for 20 steps\nwait 60 steps";

    /// <summary>Three blows of the shovel. The picture shows the pieces shortly after the last one.</summary>
    private const string BreakTheWall = "hold move-right for 90 steps\nhold move-right and move-up for 30 steps\nhold move-up for 25 steps\n"
        + "hold swing for 1 step\nwait 24 steps\nhold swing for 1 step\nwait 24 steps\nhold swing for 1 step\nwait 22 steps";

    private static readonly ScreenSize Size = new(640, 360);

    [Theory]
    [InlineData("Middle.png", "wait 30 steps")]
    [InlineData("Low.png", "press next-view\nwait 30 steps")]
    [InlineData("High.png", "press next-view\npress next-view\nwait 30 steps")]
    [InlineData("Moonlight.png", "press next-light\nwait 30 steps")]
    [InlineData("BehindThePillar.png", GoBehindThePillar)]
    [InlineData("Fight.png", "wait 300 steps\nhold swing for 1 step\nwait 10 steps")]
    [InlineData("BreakingWall.png", BreakTheWall)]
    public void TheRoomLooksLikeItsPicture(string fileName, string script)
    {
        SavedPicture.AssertLooksLike(fileName, Draw(FirstRoom, script));
    }

    /// <summary>The ways are closed around the chest, open in the resting place, and lead away from the visitor, who says something.</summary>
    [Theory]
    [InlineData("ClosedWays.png", "treasure-vault", "wait 45 steps")]
    [InlineData("RestingPlace.png", "rope-chamber", "wait 45 steps")]
    [InlineData("Visitor.png", "mole-den", "hold move-up for 40 steps\nhold move-left for 90 steps\nwait 10 steps")]
    public void AMirroredRoomLooksLikeItsPicture(string fileName, string room, string script)
    {
        SavedPicture.AssertLooksLike(fileName, Draw(room, script, isMirrored: true));
    }

    /// <summary>All rooms share the pieces of the walls that break, so what broke in one room has to be whole in the next one.</summary>
    [Fact]
    public void NothingOfTheRoomBeforeIsLeft()
    {
        using HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(
            start => new ActionRogueliteGame(start), canTakeScreenshots: true, screenSize: new ScreenSize(640, 360));
        game.Play("press menu-select\npress menu-select\npress menu-select");
        game.Game.Flow.Run.TryRoom(FirstRoom);
        game.Play(BreakTheWall);
        Assert.True(game.Game.Flow.Visit.SoftWalls.BrokenCount > 0);

        game.Game.Flow.Run.TryRoom(FirstRoom);
        game.Play("wait 30 steps");

        SavedPicture.AssertLooksLike("Middle.png", game.TakeScreenshot());
    }

    /// <summary>The visit is over then, so only the picture shows how she climbs. Nothing in the rules moves.</summary>
    [Fact]
    public void SheClimbsTheRopeBehindTheMenu()
    {
        using HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(
            start => new ActionRogueliteGame(start), canTakeScreenshots: true, screenSize: Size);
        game.Play("press menu-select\npress menu-select\npress menu-select");
        game.Game.Flow.Run.TryRoom("rope-chamber");
        RoomVisit visit = game.Game.Flow.Visit;
        Vector2 rope = visit.Room.FindPlace(RoomKinds.RopeMark)!.Value;
        AutomaticPlayer player = new();

        for (int step = 0; step < 600 && !visit.IsAtRope; step++)
        {
            Vector2 way = player.FindWay(visit, rope);
            string direction = MathF.Abs(way.X) > MathF.Abs(way.Y) ? (way.X > 0f ? "move-right" : "move-left") : way.Y > 0f ? "move-up" : "move-down";
            game.Play($"hold {direction} for 1 step");
        }

        game.Play("press swing\nwait 40 steps");
        Vector2 feet = visit.Feet;
        Image first = game.TakeScreenshot();
        game.Play("wait 20 steps");
        Image second = game.TakeScreenshot();

        Assert.Equal((VisitEnd.ClimbedRope, GameScreen.NightOver, feet), (visit.End, game.Game.Flow.Screen, visit.Feet));
        Assert.True(CountChangedPixels(first, second) > 100, "Nobody climbs.");
        SavedPicture.AssertLooksLike("Climbing.png", second);
    }

    [Fact]
    public void TheMapOfANightLooksLikeItsPicture()
    {
        const string ChooseNight = "press pause\npress menu-up\npress menu-select\npress menu-down\npress menu-select\n"
            + "press digit-0\npress digit-4\npress digit-7\npress digit-1\npress digit-1\nwait 2 steps";
        SavedPicture.AssertLooksLike("NightMap.png", Draw(FirstRoom, ChooseNight));
    }

    /// <summary>The pillar is as wide as she is, so without the drawn line nobody would know where she is.</summary>
    [Fact]
    public void ALineShowsWhereSheIsBehindThePillar()
    {
        int linePixels = CountLinePixels(Draw(FirstRoom, GoBehindThePillar)) - CountLinePixels(Draw(FirstRoom, "wait 30 steps"));

        Assert.True(linePixels > 40, $"Only {linePixels} more pixels have the color of the line.");
    }

    private static int CountChangedPixels(Image first, Image second)
    {
        return (from y in Enumerable.Range(0, first.Height)
                from x in Enumerable.Range(0, first.Width)
                where first.GetPixel(x, y) != second.GetPixel(x, y)
                select x).Count();
    }

    /// <summary>Counts the pixels in the light yellow of the line in <c>look.json</c>. The flames of the torches have a few of them too.</summary>
    private static int CountLinePixels(Image picture)
    {
        // The help line at the lower edge is left out.
        return (from y in Enumerable.Range(0, picture.Height - 30)
                from x in Enumerable.Range(0, picture.Width)
                let color = picture.GetPixel(x, y)
                where color.Red > 0.85f && color.Green is > 0.6f and < 0.88f && color.Blue is > 0.3f and < 0.6f
                select color).Count();
    }

    private static Image Draw(string room, string script, bool isMirrored = false)
    {
        return SavedPicture.Draw(() =>
        {
            using HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(
                start => new ActionRogueliteGame(start), canTakeScreenshots: true, screenSize: Size);
            game.Play("press menu-select\npress menu-select\npress menu-select");
            game.Game.Flow.Run.TryRoom(room, isMirrored);
            game.Play(script);
            return game.TakeScreenshot();
        });
    }
}
