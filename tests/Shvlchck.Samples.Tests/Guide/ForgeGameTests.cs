// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about bright light, blur and hot air.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class ForgeGameTests
{
    private const int MiddleX = 640;

    /// <summary>The camera shows 5 units in 720 pixels and looks half a unit above the iron.</summary>
    private const int IronY = 360 + (720 / 10);

    [Fact]
    public void TheIronIsMuchBrighterThanTheColorOfItsTexture()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<ForgeGame> game = Start(data);
        game.Play("wait 1 step");

        Color iron = game.TakeScreenshot().GetPixel(MiddleX, IronY);

        Assert.True(iron.Red > 0.9f, $"The iron was {iron}.");
        Assert.True(iron.Green > 0.5f, $"The iron was {iron}.");
        Assert.True(iron.Red > iron.Blue, $"The iron was {iron}.");
    }

    [Fact]
    public void TheHotAirMovesAndNothingElseDoes()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<ForgeGame> game = Start(data);
        game.Play("wait 600 steps");
        Image before = game.TakeScreenshot();
        game.Play("wait 20 steps");
        Image after = game.TakeScreenshot();

        Assert.True(CountChanges(before, after, firstX: 480, lastX: 800) > 100);
        Assert.Equal(0, CountChanges(before, after, firstX: 0, lastX: 400));
    }

    [Fact]
    public void TheBlurBeginsBehindTheIron()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<ForgeGame> game = Start(data);
        game.Play("wait 1 step");
        _ = game.TakeScreenshot();

        Assert.InRange(game.Game.SharpUntil, 2f, 20f);
    }

    private static HeadlessGame<ForgeGame> Start(GameData data)
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            return HeadlessGame.Start(_ => new ForgeGame(), canTakeScreenshots: true, data: data);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
            throw;
        }
    }

    /// <summary>Counts the pixels that differ by more than rounding.</summary>
    private static int CountChanges(Image first, Image second, int firstX, int lastX)
    {
        int count = 0;

        for (int y = 0; y < first.Height; y++)
        {
            for (int x = firstX; x <= lastX; x++)
            {
                Color one = first.GetPixel(x, y);
                Color other = second.GetPixel(x, y);
                bool isSame = MathF.Abs(one.Red - other.Red) < 0.02f && MathF.Abs(one.Blue - other.Blue) < 0.02f;
                count += isSame ? 0 : 1;
            }
        }

        return count;
    }
}
