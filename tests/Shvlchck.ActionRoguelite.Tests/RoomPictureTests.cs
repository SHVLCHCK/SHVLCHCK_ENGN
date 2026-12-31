// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests;

/// <summary>Draws the real room, and compares it with pictures that a person has checked.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class RoomPictureTests
{
    private const string Play = "press menu-select\n";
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
        SavedPicture.AssertLooksLike(fileName, Draw(Play + script));
    }

    /// <summary>The pillar is as wide as she is, so without the drawn line nobody would know where she is.</summary>
    [Fact]
    public void ALineShowsWhereSheIsBehindThePillar()
    {
        int linePixels = CountLinePixels(Draw(Play + GoBehindThePillar)) - CountLinePixels(Draw(Play + "wait 30 steps"));

        Assert.True(linePixels > 40, $"Only {linePixels} more pixels have the color of the line.");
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

    private static Image Draw(string script)
    {
        return SavedPicture.Draw(() =>
        {
            using HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(
                start => new ActionRogueliteGame(start), canTakeScreenshots: true, screenSize: Size);
            game.Play(script);
            return game.TakeScreenshot();
        });
    }
}
