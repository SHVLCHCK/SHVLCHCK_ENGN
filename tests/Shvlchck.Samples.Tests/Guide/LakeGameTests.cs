// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about water.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class LakeGameTests : IDisposable
{
    private const string Throw = "move mouse to 640 480\npress throw\nwait 2 steps";
    private const int MiddleX = 640;

    private readonly GuideGameData folder = new("lake-game", ("effects/water/mountain-lake.json", "effects/mountain-lake.json"));

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AStoneMakesRingsThatComeToRest()
    {
        using HeadlessGame<LakeGame> game = HeadlessGame.Start(start => new LakeGame(start), data: folder.Data);
        game.Play("wait 5 steps");
        Assert.False(game.Game.HasRings);

        game.Play(Throw);
        Assert.True(game.Game.HasRings);

        game.Play("wait 3000 steps");
        Assert.False(game.Game.HasRings);
    }

    [Fact]
    public void TheLakeMirrorsTheWall()
    {
        using HeadlessGame<LakeGame> game = StartWithPictures();
        game.Play("wait 1 step");
        Image calm = game.TakeScreenshot();

        // The wall stands on the far shore, so its mirror is where the ground begins.
        Color belowTheWall = FindMean(calm, firstY: 395, lastY: 420);
        Color nearTheViewer = FindMean(calm, firstY: 570, lastY: 630);
        Assert.True(belowTheWall.Red > belowTheWall.Blue, $"Near the wall, the water is {belowTheWall}.");
        Assert.True(belowTheWall.Red - belowTheWall.Blue > nearTheViewer.Red - nearTheViewer.Blue, $"{belowTheWall}, and {nearTheViewer} near the viewer.");
    }

    private HeadlessGame<LakeGame> StartWithPictures()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            return HeadlessGame.Start(start => new LakeGame(start), canTakeScreenshots: true, data: folder.Data);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
            throw;
        }
    }

    private static Color FindMean(Image picture, int firstY, int lastY)
    {
        float red = 0f;
        float green = 0f;
        float blue = 0f;
        int count = 0;

        for (int y = firstY; y <= lastY; y++)
        {
            for (int x = MiddleX - 40; x <= MiddleX + 40; x++)
            {
                Color color = picture.GetPixel(x, y);
                red += color.Red;
                green += color.Green;
                blue += color.Blue;
                count++;
            }
        }

        return new Color(red / count, green / count, blue / count);
    }
}
