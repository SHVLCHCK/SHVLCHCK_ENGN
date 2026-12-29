// 261228_code
// 261228_documentation
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about spells.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class SpellGameTests : IDisposable
{
    private readonly GuideGameData folder = new("spell-game");
    private readonly HeadlessGame<SpellGame> game;

    public SpellGameTests()
    {
        game = HeadlessGame.Start(start => new SpellGame(start), data: folder.Data);
    }

    public void Dispose()
    {
        game.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void ABeamGoesOnWhileItsKeyIsHeldAndHitsTheShield()
    {
        game.Play("hold beam for 50 steps");

        Assert.True(game.Game.IsRayPlaying);
        Assert.Equal(3, game.Game.ShieldHits);

        game.Play("wait 120 steps");

        Assert.False(game.Game.IsRayPlaying);
        Assert.Equal(3, game.Game.ShieldHits);
    }

    [Fact]
    public void AFrozenFigureLooksDifferentForAWhile()
    {
        Assert.False(game.Game.IsSomebodyFrozen);

        game.Play("press freeze\nwait 60 steps");

        Assert.True(game.Game.IsSomebodyFrozen);

        game.Play("wait 240 steps");

        Assert.False(game.Game.IsSomebodyFrozen);
    }

    [Fact]
    public void LightningIsSeenAndIsGoneSoon()
    {
        Assert.NotEqual(TakePicture("wait 5 steps"), TakePicture("press chain\nwait 3 steps"));
        Assert.Equal(TakePicture("wait 200 steps"), TakePicture("press chain\nwait 198 steps"));
    }

    private static byte[] TakePicture(string script)
    {
        using GuideGameData ownFolder = new("spell-game");
        using HeadlessGame<SpellGame> played = HeadlessGame.Start(start => new SpellGame(start), canTakeScreenshots: true, data: ownFolder.Data);
        played.Play(script);
        return played.TakeScreenshot().ToPng();
    }
}
