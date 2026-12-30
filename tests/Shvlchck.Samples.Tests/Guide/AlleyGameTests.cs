// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about lamps in a world with depth.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class AlleyGameTests
{
    /// <summary>The row of the picture that shows the ground a little in front of the lamps.</summary>
    private const int GroundY = 480;
    private const int BelowStreetLampX = 420;
    private const int BesideTorchX = 900;
    private const int BetweenLampsX = 660;

    [Fact]
    public void TheLampsLightTheGroundAroundThem()
    {
        using GameData data = GuideTests.OpenStarterData();
        using HeadlessGame<AlleyGame> game = Start(data);
        game.Play("wait 1 step");

        Image picture = game.TakeScreenshot();
        Color belowStreetLamp = picture.GetPixel(BelowStreetLampX, GroundY);
        Color besideTorch = picture.GetPixel(BesideTorchX, GroundY);
        Color between = picture.GetPixel(BetweenLampsX, GroundY);

        Assert.True(belowStreetLamp.Red > 1.5f * between.Red, $"{belowStreetLamp} below the street lamp, and {between} between the lamps.");
        Assert.True(besideTorch.Red > 1.5f * between.Red, $"{besideTorch} beside the torch, and {between} between the lamps.");
        Assert.True(besideTorch.Red > 1.2f * besideTorch.Blue, $"The torch is orange, but its light is {besideTorch}.");
    }

    private static HeadlessGame<AlleyGame> Start(GameData data)
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            return HeadlessGame.Start(_ => new AlleyGame(), canTakeScreenshots: true, data: data);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
            throw;
        }
    }
}
