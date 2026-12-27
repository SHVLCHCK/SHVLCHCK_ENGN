// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about particles and a view that shakes.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class SparksGameTests
{
    [Fact]
    public void ABlowMakesSparksAndShakesTheViewForAMoment()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<SparksGame> game = HeadlessGame.Start(_ => new SparksGame(), data: data);
        game.Play("wait 55 steps");
        int before = game.Game.Cloud.Count;
        Assert.False(game.Game.IsShaking);

        game.Play("wait 10 steps");
        Assert.True(game.Game.Cloud.Count >= before + 30, $"There were {before}, and now there are {game.Game.Cloud.Count}.");
        Assert.True(game.Game.IsShaking);

        game.Play("wait 40 steps");
        Assert.True(game.Game.Cloud.Count < before + 30);
        Assert.False(game.Game.IsShaking);
    }

    [Fact]
    public void ACalmViewDoesNotShake()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<SparksGame> game = HeadlessGame.Start(_ => new SparksGame { IsCalm = true }, data: data);
        bool hasShaken = false;

        game.Play("wait 120 steps", afterStep: () => hasShaken |= game.Game.IsShaking);

        Assert.False(hasShaken);
        Assert.NotEqual(0, game.Game.Cloud.Count);
    }

    [Fact]
    public void TheSparksCanBeSeen()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");
        using GameData data = GuideTests.OpenStarterData();

        try
        {
            using HeadlessGame<SparksGame> game = HeadlessGame.Start(_ => new SparksGame(), canTakeScreenshots: true, data: data);
            game.Play("wait 70 steps");
            Assert.True(CountBrightPixels(game.TakeScreenshot()) > 100);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    /// <summary>Nothing else in this game is bright and yellow or red.</summary>
    private static int CountBrightPixels(Image picture)
    {
        return (from y in Enumerable.Range(0, picture.Height)
                from x in Enumerable.Range(0, picture.Width)
                let color = picture.GetPixel(x, y)
                where color.Red > 0.8f && color.Blue < 0.7f
                select color).Count();
    }
}
