// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about music that follows the game and about lists of results.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class BearGameTests : IDisposable
{
    private readonly GuideGameData folder = new(["keys-game", "bear-game"]);
    private readonly PlayerFiles player = PlayerFiles.InMemory();
    private readonly GameData data;

    public BearGameTests()
    {
        string song = Path.Combine(folder.FolderPath, "songs", "test1.song");
        Directory.CreateDirectory(Path.GetDirectoryName(song)!);
        File.Copy(Path.Combine(SavedSchema.FindRepository(), "games/prototypes/Jukebox/src/data/songs/test1.song"), song);
        data = GameData.OpenFolder(folder.FolderPath);
    }

    public void Dispose()
    {
        data.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void TheMusicChangesNearTheBearAndLastsOnForAWhile()
    {
        using HeadlessGame<BearGame> game = Start(canDraw: false);
        Assert.Equal("calm", Play(game, "wait 30 steps", "mood"));
        Assert.Equal("bearNear", Play(game, "hold menu-right for 90 steps", "mood"));

        // At the other side of the bear, the mood lasts on.
        Assert.Equal("bearNear", Play(game, "hold menu-right for 40 steps", "mood"));
        Assert.Equal("combat", Play(game, "wait 1 step", "askedState"));
        Assert.Equal("calm", Play(game, "wait 240 steps", "mood"));
    }

    [Fact]
    public void AFasterWalkIsTheNewBestAndASlowerOneIsBelowIt()
    {
        using (HeadlessGame<BearGame> game = Start(canDraw: false))
        {
            game.Play("wait 60 steps\nhold menu-right for 190 steps");
            Assert.Contains("is the best time so far!", game.GetState().ToJson(), StringComparison.Ordinal);
            game.Play("wait 1 step\npress menu-select\nhold menu-right for 190 steps");
            Assert.Contains("is the best time so far!", game.GetState().ToJson(), StringComparison.Ordinal);
        }

        using HeadlessGame<BearGame> afterRestart = Start(canDraw: false);
        afterRestart.Play("wait 120 steps\nhold menu-right for 190 steps");
        Assert.Contains("is number 3 in the list.", afterRestart.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void ThePageWithTheNewPlaceCanBeDrawn()
    {
        SavedPicture.Draw(() =>
        {
            using HeadlessGame<BearGame> game = Start(canDraw: true);
            game.Play("wait 60 steps\nhold menu-right for 190 steps\nwait 1 step\npress menu-select\nhold menu-right for 190 steps");
            game.Play("wait 1 step\npress menu-select\nwait 30 steps\nhold menu-right for 190 steps");
            return game.TakeScreenshot();
        });
    }

    private static string Play(HeadlessGame<BearGame> game, string script, string value)
    {
        game.Play(script);
        string line = game.GetState().ToJson().Split('\n').First(line => line.Contains($"\"{value}\"", StringComparison.Ordinal));
        return line.Split(':')[1].Trim(' ', ',', '"', '\r');
    }

    private HeadlessGame<BearGame> Start(bool canDraw)
    {
        return HeadlessGame.Start(start => new BearGame(start), canTakeScreenshots: canDraw, data: data, playerFiles: player);
    }
}
