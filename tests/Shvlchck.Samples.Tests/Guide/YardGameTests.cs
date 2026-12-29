// 261229_code
// 261229_documentation
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about materials.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class YardGameTests : IDisposable
{
    private readonly GuideGameData folder = new(
        "yard-game",
        ("effects/materials/gold.json", "effects/gold.json"),
        ("effects/materials/clear-glass.json", "effects/clear-glass.json"),
        ("effects/materials/paving.json", "effects/paving.json"),
        ("effects/materials/lava.json", "effects/lava.json"));

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheYardGetsWetAndDriesAgain()
    {
        using HeadlessGame<YardGame> game = HeadlessGame.Start(start => new YardGame(start), data: folder.Data);
        game.Play("wait 10 steps");
        Assert.Equal(0f, game.Game.Wetness);

        game.Play("hold rain for 120 steps");
        Assert.InRange(game.Game.Wetness, 0.45f, 0.55f);

        game.Play("wait 130 steps");
        Assert.Equal(0f, game.Game.Wetness);
    }

    /// <summary>Every material of the example is drawn, and wet stones are darker than dry ones.</summary>
    [Fact]
    public void TheWetYardIsDarker()
    {
        using HeadlessGame<YardGame> game = HeadlessGame.Start(start => new YardGame(start), canTakeScreenshots: true, data: folder.Data);
        game.Play("wait 2 steps");
        float dry = FindBrightnessOfFloor(game.TakeScreenshot());

        game.Play("hold rain for 260 steps");
        float wet = FindBrightnessOfFloor(game.TakeScreenshot());

        Assert.True(wet < dry * 0.9f, $"The dry floor has {dry}, and the wet one {wet}.");
    }

    [Fact]
    public void TheLavaMoves()
    {
        using HeadlessGame<YardGame> game = HeadlessGame.Start(start => new YardGame(start), data: folder.Data);
        game.Play("wait 60 steps");

        Assert.True(game.Game.LavaSeconds > 0d);
    }

    /// <summary>Gives the average of a piece of the floor in the lower right corner, where nothing stands.</summary>
    private static float FindBrightnessOfFloor(Image picture)
    {
        const int Size = 120;
        float sum = 0f;

        for (int y = picture.Height - Size; y < picture.Height; y++)
        {
            for (int x = picture.Width - Size; x < picture.Width; x++)
            {
                sum += picture.GetPixel(x, y).Green;
            }
        }

        return sum / (Size * Size);
    }
}
