// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about a value that follows a goal, and about smaller copies of a picture.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class LiftGameTests
{
    [Fact]
    public void ItFollowsItsGoalAndTurnsAroundOnTheWay()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<LiftGame> game = HeadlessGame.Start(_ => new LiftGame(), data: data);

        game.Play("press move-right\nwait 10 steps");
        float onTheWay = game.Game.Height;
        Assert.InRange(onTheWay, 0.5f, 2.9f);

        // It still rises for a moment, because it does not stop with a jerk.
        game.Play("hold move-right for 1 step");
        Assert.True(game.Game.Height > onTheWay);

        game.Play("wait 90 steps");
        Assert.Equal(0f, game.Game.Height, 0.01f);
    }

    [Fact]
    public void APictureWithSmallerCopiesCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");
        using GameData data = GuideTests.OpenStarterData();

        try
        {
            using HeadlessGame<LiftGame> game = HeadlessGame.Start(_ => new LiftGame(), canTakeScreenshots: true, data: data);
            Image picture = game.TakeScreenshot();
            Color middle = picture.GetPixel(picture.Width / 2, picture.Height / 2);
            Assert.True(middle.Blue > 0.2f, $"The middle is {middle}.");
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }
}
