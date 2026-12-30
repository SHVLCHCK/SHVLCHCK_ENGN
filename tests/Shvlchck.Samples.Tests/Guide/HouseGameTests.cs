// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Engine;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about sounds that come from a place, and rooms.</summary>
public sealed class HouseGameTests : IDisposable
{
    private readonly GuideGameData folder = new(
        "house-game",
        ("effects/sounds/step-on-stone.json", "effects/sounds/step-on-stone.json"),
        ("effects/sounds/far-blast.json", "effects/sounds/far-blast.json"),
        ("effects/sounds/fireplace.json", "effects/sounds/fireplace.json"),
        ("effects/sounds/church.json", "effects/sounds/church.json"));

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AWalkThroughTheDoorLeadsIntoTheEcho()
    {
        using HeadlessGame<HouseGame> game = HeadlessGame.Start(start => new HouseGame(start), data: folder.Data);
        game.Play("hold walk for 121 steps");
        Assert.Equal(4, game.PlayedSounds.Count(sound => sound.File == "effects/sounds/step-on-stone.json"));
        Assert.Null(game.Game.Space.ListenerRoom);

        game.Play("hold walk for 121 steps");
        Assert.Same(game.Game.Church, game.Game.Space.ListenerRoom);
        Assert.True(game.Game.Fire!.IsPlaying);
    }

    [Fact]
    public void ADiveAndABlastChangeWhatIsHeard()
    {
        using HeadlessGame<HouseGame> game = HeadlessGame.Start(start => new HouseGame(start), data: folder.Data);
        game.Play("press dive\npress blast\npress close\nwait 2 steps");
        Assert.Equal(SoundFilter.UnderWater, game.Game.Space.Filter);
        Assert.Contains(game.PlayedSounds, sound => sound.File == "effects/sounds/far-blast.json");

        game.Play("press dive\nwait 1 step");
        Assert.Null(game.Game.Space.Filter);
    }
}
