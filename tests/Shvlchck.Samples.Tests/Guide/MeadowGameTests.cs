// 261230_code
// 261230_documentation
using System.Text.Json.Nodes;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for fights and crowds.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class MeadowGameTests : IDisposable
{
    private readonly GuideGameData folder = new("meadow-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AllRatsComeAndASwingDrivesThemOff()
    {
        using HeadlessGame<MeadowGame> game = Start();
        game.Play("wait 300 steps");
        Assert.Equal((7, 0), (Read(game, "rats"), Read(game, "beatenRats")));

        game.Play(string.Concat(Enumerable.Repeat(
            "press move-right\npress swing\nwait 30 steps\npress move-left\npress swing\nwait 30 steps\n", 20)));

        Assert.Equal((0, 7), (Read(game, "rats"), Read(game, "beatenRats")));
    }

    [Fact]
    public void TheMeadowLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<MeadowGame> game = Start(canTakeScreenshots: true);
            game.Play("wait 200 steps\npress move-right\npress swing\nwait 8 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("Meadow.png", picture);
    }

    private HeadlessGame<MeadowGame> Start(bool canTakeScreenshots = false)
    {
        return HeadlessGame.Start(start => new MeadowGame(start), canTakeScreenshots: canTakeScreenshots, data: folder.Data);
    }

    private static int Read(HeadlessGame<MeadowGame> game, string name)
    {
        return (int)JsonNode.Parse(game.GetState().ToJson())![name]!;
    }
}
