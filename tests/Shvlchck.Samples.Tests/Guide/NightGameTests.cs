// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about light.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class NightGameTests
{
    private const int MiddleY = 360;

    /// <summary>The camera shows 10 units in 720 pixels, so one unit has 72.</summary>
    private const int LanternX = 640;
    private const int GrassBesideLanternX = LanternX + 72;
    private const int DarkGrassX = LanternX + (72 * 6);
    private const int MarkX = LanternX - (72 * 6);

    private static readonly Color Mark = new(0.3f, 0.5f, 0.9f);

    [Fact]
    public void TheLanternLightsTheGrassAroundItAndTheMarkStaysBright()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<NightGame> game = Start(data);
        game.Play("wait 1 step");

        Image night = game.TakeScreenshot();

        Assert.True(GetBrightness(night, GrassBesideLanternX) > 1.3f * GetBrightness(night, DarkGrassX));
        AssertClose(Mark, night.GetPixel(MarkX, MiddleY));
    }

    [Fact]
    public void TheMorningComesSlowly()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<NightGame> game = Start(data);
        game.Play("wait 60 steps");
        float night = GetBrightness(game.TakeScreenshot(), DarkGrassX);
        game.Play("wait 240 steps");
        float dawn = GetBrightness(game.TakeScreenshot(), DarkGrassX);
        game.Play("wait 180 steps");
        float day = GetBrightness(game.TakeScreenshot(), DarkGrassX);

        Assert.True(night < dawn && dawn < day, $"The grass was {night} at night, {dawn} at dawn and {day} by day.");
    }

    private static HeadlessGame<NightGame> Start(GameData data)
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            return HeadlessGame.Start(_ => new NightGame(), canTakeScreenshots: true, data: data);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
            throw;
        }
    }

    private static float GetBrightness(Image picture, int x)
    {
        Color color = picture.GetPixel(x, MiddleY);
        return color.Red + color.Green + color.Blue;
    }

    /// <summary>The dark corners reach a little into the picture, so the mark may be a trace darker.</summary>
    private static void AssertClose(Color expected, Color actual)
    {
        Assert.Equal(expected.Red, actual.Red, tolerance: 0.03f);
        Assert.Equal(expected.Green, actual.Green, tolerance: 0.03f);
        Assert.Equal(expected.Blue, actual.Blue, tolerance: 0.03f);
    }
}
