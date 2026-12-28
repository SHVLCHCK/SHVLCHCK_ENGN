// 261228_code
// 261228_documentation
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about effects from the library.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class BlastGameTests
{
    private const string Click = "move mouse to 400 300\npress hit\nwait 2 steps";

    [Fact]
    public void AClickStartsTheEffectWithItsSoundAndTheViewShakes()
    {
        using GuideGameData folder = new("blast-game");
        using HeadlessGame<BlastGame> game = HeadlessGame.Start(start => new BlastGame(start), data: folder.Data);
        game.Play("wait 5 steps");
        Assert.Equal(0, game.Game.ThingCount);

        game.Play(Click);

        Assert.True(game.Game.ThingCount > 20);
        Assert.True(game.Game.IsShaking);
        Assert.Equal("sounds/heavy-hit.wav", Assert.Single(game.PlayedSounds).File);

        game.Play("wait 200 steps");
        Assert.Equal(0, game.Game.ThingCount);
        Assert.False(game.Game.IsShaking);
    }

    [Fact]
    public void SeveralClicksPlayAtOnce()
    {
        using GuideGameData folder = new("blast-game");
        using HeadlessGame<BlastGame> game = HeadlessGame.Start(start => new BlastGame(start), data: folder.Data);
        game.Play(Click);
        int one = game.Game.ThingCount;

        game.Play("move mouse to 700 300\npress hit\nwait 2 steps");

        Assert.True(game.Game.ThingCount > one);
        Assert.Equal(2, game.PlayedSounds.Count);
    }

    [Fact]
    public void AGameCanDrawAStyleWithANumberOfPicturesOfItsOwn()
    {
        // Pixel art that moves 24 times in one second, and one that moves in every picture.
        ArtStyle faster = ArtStyle.PixelArt with { PicturesPerSecond = 24f };
        ArtStyle smooth = ArtStyle.PixelArt with { PicturesPerSecond = null };

        using GuideGameData folder = new("blast-game");
        Assert.Equal(24f, Effect.Read(folder.Data, "effects/heavy-hit.json", faster).Style.PicturesPerSecond);
        Assert.Null(Effect.Read(folder.Data, "effects/heavy-hit.json", smooth).Style.PicturesPerSecond);
    }
}
