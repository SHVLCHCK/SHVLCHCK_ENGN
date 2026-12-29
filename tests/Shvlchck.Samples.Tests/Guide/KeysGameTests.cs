// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about choosing keys.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class KeysGameTests : IDisposable
{
    private readonly GuideGameData folder = new("keys-game");
    private readonly PlayerFiles player = PlayerFiles.InMemory();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ThePlayerChoosesAKeyAndKeepsIt()
    {
        using (HeadlessGame<KeysGame> game = Start())
        {
            game.Play(
                """
                press pause            # opens the page, where "Jump" is selected
                press menu-select      # now the page waits for a key
                press control keyJ
                wait 1 step
                """);
            Assert.Contains("\"jump\": \"keyJ, gamepadSouth\"", game.GetState().ToJson());
            game.TakeScreenshot();

            game.Play("press menu-back\npress jump");
            Assert.Equal(1, game.Game.Jumps);
            game.TakeScreenshot();
        }

        using HeadlessGame<KeysGame> afterRestart = Start();
        afterRestart.Play("press pause");
        Assert.Contains("\"jump\": \"keyJ, gamepadSouth\"", afterRestart.GetState().ToJson());
    }

    private HeadlessGame<KeysGame> Start()
    {
        return HeadlessGame.Start(
            start => new KeysGame(start), canTakeScreenshots: true, data: folder.Data, playerFiles: player);
    }
}
