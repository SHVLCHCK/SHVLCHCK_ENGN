// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Playback;

namespace Shvlchck.DeepSett.Tests.Playback;

/// <summary>Plays the whole game without a window, and listens and looks for dust.</summary>
public sealed class SoundsInGameTests : IDisposable
{
    private const string TestItems = """
        {
          "formatVersion": 1,
          "items": { "cake": { "kind": "food", "name": "Cake", "about": "A cake.", "heals": 3 } }
        }
        """;

    private readonly TemporaryDataFolder folder = new();

    public SoundsInGameTests()
    {
        folder.Write("items.json", TestItems);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void RunningSoundsStepsAndRaisesDust()
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: null, "#S...............#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        bool hasDust = false;

        game.Play("hold move-right for 90 steps", () => hasDust |= game.Game.Effects.Count > 0);

        long[] steps = [.. Heard(game, "step").Select(sound => sound.Step)];
        Assert.True(steps.Length >= 3, $"Only {steps.Length} steps were heard.");
        Assert.All(steps.Zip(steps.Skip(1)), pair => Assert.True(pair.Second - pair.First >= 9, "Two steps are too close."));
        Assert.True(hasDust);
    }

    [Fact]
    public void WalkingSlowlyRaisesNoDust()
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: null, "#S...............#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        int mostDust = 0;

        game.Play("hold move-right and walk-slowly for 90 steps", () => mostDust = Math.Max(mostDust, game.Game.Effects.Count));

        Assert.NotEmpty(Heard(game, "step"));
        Assert.Equal(0, mostDust);
    }

    [Theory]
    [InlineData("swing")]
    [InlineData("roll")]
    public void AnActionIsHeardOnce(string action)
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: null, "#S...............#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        game.Play($"press {action}\nwait 60 steps");

        Assert.Single(Heard(game, action));
    }

    [Fact]
    public void DiggingIsHeardWhenTheBladeGoesInAndWhenTheEarthFlies()
    {
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: "cake", "#SK#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play("hold move-right for 60 steps\nwait 10 steps");

        game.Play("press use\nwait 100 steps");

        PlayedSound dig = Assert.Single(Heard(game, "dig"));
        PlayedSound thrown = Assert.Single(Heard(game, "throw"));
        Assert.True(dig.Step < thrown.Step);
        Assert.Single(Heard(game, "item"));
    }

    [Fact]
    public void AChestIsHeardAndThenWhatIsInIt()
    {
        folder.DrawFindingArea(inChest: "cake", forDoor: null, buried: null, "#S..C#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        game.Play("hold move-right for 120 steps\nwait 10 steps\npress use\nwait 5 steps");

        Assert.Single(Heard(game, "open"));
        Assert.Single(Heard(game, "item"));
    }

    [Fact]
    public void WordsThatAppearHaveAVoice()
    {
        folder.DrawTwoAreas(["##########", "#1S..2...#", "#.A.....E#", "##########"], ["F.........", "E..A.....S"]);
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        game.Play("hold move-right for 60 steps\nwait 10 steps\npress use\nwait 30 steps");

        Assert.NotEmpty(Heard(game, "talk"));
    }

    [Fact]
    public void TheVolumeOfTheSoundsCanBeSetInTheMenu()
    {
        using HeadlessGame<DeepSettGame> game = HeadlessGame.Start(start => new DeepSettGame(start), data: folder.Data);
        int before = game.Game.Flow.Settings.Current.EffectsVolume;

        // The third line of the title screen of a new player, below the music.
        game.Play("press menu-down\npress menu-down\npress menu-left");

        Assert.True(game.Game.Flow.Settings.Current.EffectsVolume < before);
        Assert.Equal(game.Game.Flow.Settings.Current.EffectsLoudness, game.Game.EffectsVolume);
        Assert.NotEmpty(Heard(game, "menu-move"));
    }

    /// <summary>A new kind of fight event must be given a sound, or be silent on purpose.</summary>
    [Fact]
    public void EveryFightEventIsDecided()
    {
        SoundsFile file = folder.Data.Read(SoundsFile.FileName, SoundsFile.Format);
        Assert.All(Enum.GetValues<FightEventKind>(), kind => SoundPlayer.Find(file, kind));
    }

    private static IEnumerable<PlayedSound> Heard(HeadlessGame<DeepSettGame> game, string name)
    {
        return game.PlayedSounds.Where(sound => sound.File == $"sounds/{name}.wav");
    }

    private HeadlessGame<DeepSettGame> StartPlaying()
    {
        HeadlessGame<DeepSettGame> game = HeadlessGame.Start(start => new DeepSettGame(start), data: folder.Data);
        game.Play("press menu-select");
        return game;
    }
}
