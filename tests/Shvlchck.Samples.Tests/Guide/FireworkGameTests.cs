// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about things that burst, painted clouds and bands.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class FireworkGameTests
{
    [Fact]
    public void ARocketBurstsIntoStarsAtTheTop()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<FireworkGame> game = HeadlessGame.Start(_ => new FireworkGame(), data: data);

        game.Play("wait 40 steps");
        Assert.Equal(1, game.Game.Cloud.Count);

        game.Play("wait 20 steps");
        Assert.Equal(40, game.Game.Cloud.Count);

        // The wind took the rocket along.
        Assert.True(game.Game.Cloud.Particles.ToArray().Average(star => star.Position.X) > 0.1f);
    }

    [Fact]
    public void TheFireAndTheTailCanBeSeen()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");
        using GameData data = GuideTests.OpenStarterData();

        try
        {
            using HeadlessGame<FireworkGame> game = HeadlessGame.Start(_ => new FireworkGame(), canTakeScreenshots: true, data: data);
            game.Play("wait 30 steps");
            Image picture = game.TakeScreenshot();

            Assert.True(CountPixels(picture, color => color.Red > 0.6f && color.Blue < 0.5f) > 100);
            Assert.True(CountPixels(picture, color => color.Blue > 0.6f && color.Blue > color.Red) > 100);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    private static int CountPixels(Image picture, Func<Color, bool> isWanted)
    {
        return Enumerable.Range(0, picture.Width * picture.Height)
            .Count(index => isWanted(picture.GetPixel(index % picture.Width, index / picture.Width)));
    }
}
