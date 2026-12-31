// 261230_code
// 261230_documentation
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Music;
using Shvlchck.Tests.Shared;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests what a story asks of the song and which sounds it plays. Nothing is heard.</summary>
public sealed class SoundTests
{
    [Fact]
    public void TheTitleHasTheMusicOfTheMenusAndTheStoryThatOfItsPlace()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        game.Play("wait 1 step");
        Assert.Equal("menus", game.Game.Director!.Music.Place);
        Assert.Contains(game.PlayedSounds, sound => sound.IsMusic);

        game.Choose("New story");
        game.Play("wait 1 step");

        Assert.NotEqual("menus", game.Game.Director.Music.Place);
        Assert.NotEqual("menus", game.Game.Director.Music.Player!.NextState ?? game.Game.Director.Music.Player.State);
    }

    [Fact]
    public void AStoryToHoneyForWaterAsksForItsStatesTunesAndSounds()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        game.Choose("New story");

        List<string> asked = ReadAndListen(game, "honey-for-water");

        Assert.All(
            [
                "state:village", "state:well", "state:jar", "state:badger", "tune:areaEntered", "tune:discovery",
                "tune:bossAppears", "tune:puzzleSolved",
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

        List<string> asked = ReadAndListen(game, "deep-water");

        Assert.Contains("tune:questComplete", asked);
        Assert.DoesNotContain("tune:puzzleSolved", asked);
    }

    [Theory]
    [InlineData("honey-for-water")]
    [InlineData("deep-water")]
    public void TheMusicOfAStoryChangesInTheSameStepsAsEver(string ending)
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        MusicRecording recording = new(() => (game.Game.Director!.Music.Player, game.Game.Director.Music.Volume));
        game.Play("wait 30 steps\npress menu-select\nwait 60 steps\npress pause\nwait 200 steps\npress pause", Listen);

        game.ReadAlong(TestWays.All.First(way => way.Ending == ending), Listen);
        game.Play("wait 600 steps", Listen);

        recording.AssertIsAsSaved("Shvlchck.WellSpoken.Tests", ending);

        void Listen()
        {
            recording.Listen(game.StepCount);
        }
    }

    [Fact]
    public void HoldingTheButtonAtAJarSoundsTheWaxComingLoose()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();

        for (int press = 0; press < 1000 && game.GetReader().Task is null; press++)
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
        game.ReadUntil(_ => game.Game.Director!.Ambient is not null);
        game.Play("press pause");
        string? name = game.Game.Director!.Ambient;
        Assert.NotNull(name);
        int begun = game.PlayedSounds.Count(sound => sound.File.Contains(name, StringComparison.Ordinal));

        game.Play("wait 600 steps");

        // The pause is in the same place, so the sound goes on.
        Assert.Equal(begun, game.PlayedSounds.Count(sound => sound.File.Contains(name, StringComparison.Ordinal)));
    }

    /// <summary>Reads a whole story, and lists everything that was asked of the song.</summary>
    private static List<string> ReadAndListen(HeadlessGame<WellSpokenGame> game, string ending)
    {
        List<string> asked = [];
        game.ReadAlong(TestWays.All.First(way => way.Ending == ending), Listen);
        return asked;

        void Listen()
        {
            GameMusic music = game.Game.Director!.Music;

            if (music.RequestedState is string state)
            {
                asked.Add($"state:{state}");
            }

            if (music.RequestedTune is string tune)
            {
                asked.Add($"tune:{tune}");
            }
        }
    }
}
