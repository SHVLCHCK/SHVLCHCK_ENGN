// 261228_code
// 261228_documentation
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests what a story asks of the song and which sounds it plays. Nothing is heard.</summary>
public sealed class SoundTests
{
    [Fact]
    public void TheTitleHasTheMusicOfTheMenusAndTheStoryThatOfItsPlace()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        game.Play("wait 1 step");
        Assert.Equal("menus", game.Game.Music!.State);
        Assert.Contains(game.PlayedSounds, sound => sound.IsMusic);

        game.Choose("New story");
        game.Play("wait 1 step");

        Assert.NotEqual("menus", game.Game.Music.State);
        Assert.Contains($"state:{game.Game.Music.State}", game.Game.Music.Asked);
    }

    [Fact]
    public void AStoryToHoneyForWaterAsksForItsStatesStingersAndSounds()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        game.Choose("New story");

        game.ReadAlong(StoryWays.All.First(way => way.Ending == "honey-for-water"));

        List<string> asked = game.Game.Music!.Asked;
        Assert.All(
            [
                "state:village", "state:well", "state:jar", "state:badger", "stinger:AreaEntered", "stinger:Discovery",
                "stinger:BossAppears", "stinger:PuzzleSolved",
            ],
            expected => Assert.Contains(expected, asked));
        Assert.All(
            [
                "step-grass", "step-mud", "rope", "clay", "wax-off", "jar-cracks", "paws", "stone-falls", "water-back",
                "menu-select",
            ],
            name => Assert.Contains(game.PlayedSounds, sound => sound.File.Contains(name, StringComparison.Ordinal)));
    }

    [Fact]
    public void DeepWaterHasTheTuneForOnlyALittleWater()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        game.Choose("New story");

        game.ReadAlong(StoryWays.All.First(way => way.Ending == "deep-water"));

        Assert.Contains("stinger:QuestComplete", game.Game.Music!.Asked);
        Assert.DoesNotContain("stinger:PuzzleSolved", game.Game.Music.Asked);
    }

    [Fact]
    public void HoldingTheButtonAtAJarSoundsTheWaxComingLoose()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();

        for (int press = 0; press < 1000 && game.GetReader().Opening is null; press++)
        {
            game.Play(game.GetReader().Box.Choices.Count > 0 ? "wait 20 steps\npress go-on" : "press go-on");
        }

        game.Play("wait 10 steps\nhold go-on for 60 steps");

        Assert.Contains(game.PlayedSounds, sound => sound.File.Contains("wax-loose", StringComparison.Ordinal));
    }

    [Fact]
    public void ThePlaceKeepsItsQuietSoundWithoutBeginningItAgain()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.ReadUntil(_ => game.Game.Music!.Ambient is not null);
        game.Play("press pause");
        string? name = game.Game.Music!.Ambient;
        Assert.NotNull(name);
        int begun = game.PlayedSounds.Count(sound => sound.File.Contains(name, StringComparison.Ordinal));

        game.Play("wait 600 steps");

        // The pause is in the same place, so the sound goes on.
        Assert.Equal(begun, game.PlayedSounds.Count(sound => sound.File.Contains(name, StringComparison.Ordinal)));
    }
}
