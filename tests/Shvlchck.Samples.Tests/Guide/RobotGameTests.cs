// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about rooms in 3D and somebody with joints.</summary>
public sealed class RobotGameTests : IDisposable
{
    private readonly GuideGameData folder = new("robot-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheRobotWalksInItsOwnLight()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            using HeadlessGame<RobotGame> game = HeadlessGame.Start(start => new RobotGame(start), canTakeScreenshots: true, data: folder.Data);
            game.Play("hold move-up for 60 steps\nhold move-right for 60 steps\nhold move-down for 20 steps");
            Image picture = game.TakeScreenshot();
            ChestGameTests.SaveForEyes(picture, "robot-game.png");

            string state = game.GetState().ToJson();
            Assert.DoesNotContain("\"footsteps\": 0", state);
            Assert.True(ChestGameTests.Count(picture, color => color.Blue > 0.4f && color.Blue > color.Red * 1.8f) > 20, "The robot's blue window is missing.");
            Assert.True(ChestGameTests.Count(picture, color => color.Red > color.Blue && color.Red > 0.25f) > 2000, "The light of the lamp is missing.");
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }
}
