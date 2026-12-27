// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Playback;
using Shvlchck.Music;

namespace Shvlchck.DeepSett.Tests.Playback;

/// <summary>What the game asks the songs for. Nothing is heard.</summary>
public sealed class MusicTests : IDisposable
{
    private const string Village = "songs/village.song";
    private const string Forest = "songs/forest.song";
    private const string Burrow = "songs/burrow.song";
    private const string RunToTheOtherArea = "hold move-right for 100 steps\nwait 60 steps";

    /// <summary>The arena of the recorded fight.</summary>
    private static readonly string[] FightRows = Fighting.RecordedFightTests.Rows;

    private readonly TemporaryDataFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    /// <summary>
    /// The enemies beat her first, because she does nothing. Then she gets away from them for a while, and beats them all. The hits and the ways of the enemies are in
    /// <see cref="Fighting.RecordedFightTests"/>.
    /// </summary>
    [Fact]
    public void ARecordedFightAsksForTheStatesAndTunesOfWhatHappens()
    {
        folder.DrawArea(FightRows);
        using HeadlessGame<DeepSettGame> game = Start();

        IReadOnlyList<string> requests = Listen(game, "press menu-select\n" + File.ReadAllText(Path.Combine(TestData.Recordings, "fight.txt")) + "\nwait 300 steps");

        Assert.Equal(
            [
                Forest, "combat", "Failure", "Failure", "Failure", "Failure", "PlayerDeath", "exploration",
                "combat", "exploration", "combat", "Failure", "exploration",
            ],
            requests);
    }

    [Fact]
    public void AnotherPlaceFadesIntoItsOwnSong()
    {
        DrawTwoPlaces();
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        IReadOnlyList<string> requests = Listen(game, $"{RunToTheOtherArea}\nhold move-right for 70 steps\nwait 60 steps");

        Assert.Equal([Forest, Burrow, Forest], requests);
        PlayedSound[] songs = [.. game.PlayedSounds.Where(sound => sound.IsMusic)];
        Assert.Equal([Forest, Burrow, Forest], songs.Select(song => song.File));
        Assert.Equal([songs[1].Step, songs[2].Step, null], songs.Select(song => song.StoppedStep));
    }

    [Fact]
    public void ThroughAreasOfTheSamePlaceTheSongGoesOn()
    {
        folder.DrawTwoAreas(["S..A....E"], ["S..A....E"]);
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        game.Play(RunToTheOtherArea);

        Assert.Equal("Second", game.Game.Area.Name);
        Assert.Single(game.PlayedSounds, sound => sound.IsMusic);
    }

    /// <summary>She runs past a rat and out. The burrow begins calm, and so does the forest when she comes back.</summary>
    [Fact]
    public void AFightDoesNotFollowHerToAnotherPlace()
    {
        folder.Change("walk.json", "\"tilesPerSecond\": 5", "\"tilesPerSecond\": 9");
        DrawTwoPlaces("...r.......", "SA........E", "...........");
        using HeadlessGame<DeepSettGame> game = Start();

        IReadOnlyList<string> requests = Listen(game, "press menu-select\nhold move-right for 100 steps\nwait 60 steps");

        Assert.Equal([Forest, "combat", Burrow], requests);
        Assert.Equal(MusicMood.Calm, game.Game.Moods.Mood);
    }

    [Fact]
    public void AnItemHasItsTune()
    {
        folder.Write("items.json", """
            { "formatVersion": 1, "items": { "cake": { "kind": "food", "name": "Cake", "about": "A cake.", "heals": 3 } } }
            """);
        folder.DrawFindingArea(inChest: "cake", forDoor: null, buried: null, "#S..C#");
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        Assert.Equal([Forest, "ItemGet"], Listen(game, "hold move-right for 120 steps\nwait 10 steps\npress use\nwait 5 steps"));
    }

    [Fact]
    public void RestingHasItsTuneAndOneThatIsLeftOutIsNotAskedFor()
    {
        const string RestAtTheFire = "hold move-right for 60 steps\nwait 10 steps\npress use\nwait 10 steps";
        folder.DrawFindingArea(inChest: null, forDoor: null, buried: null, "#S.F#");

        using (HeadlessGame<DeepSettGame> game = StartPlaying())
        {
            Assert.Equal([Forest, "Checkpoint"], Listen(game, RestAtTheFire));
        }

        folder.Change("music.json", "    \"rest\": \"checkpoint\",\n", string.Empty);
        using HeadlessGame<DeepSettGame> withoutTune = StartPlaying();
        Assert.Equal([Forest], Listen(withoutTune, RestAtTheFire));
    }

    [Fact]
    public void AFinishedQuestHasItsTuneThatCountsMoreThanAnother()
    {
        folder.DrawTwoAreas(["##########", "#1S..2...#", "#.A.....E#", "##########"], ["F.........", "E..A.....S"]);
        folder.Write("items.json", """
            {
              "formatVersion": 1,
              "items": { "cake": { "kind": "food", "name": "Cake", "about": "A cake.", "heals": 3 } },
              "gifts": { "met-somebody": "cake" }
            }
            """);
        folder.Write("quests.json", """
            {
              "formatVersion": 1,
              "main": { "name": "Meet", "steps": [{ "doneWith": ["met-somebody"], "says": "Talk." }], "finished": "Done." }
            }
            """);
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        IReadOnlyList<string> requests = Listen(game, "hold move-right for 60 steps\nwait 10 steps\npress use\nwait 30 steps");

        Assert.True(game.Game.Inventory!.Has("cake"));
        Assert.Equal([Forest, "QuestComplete"], requests);
    }

    /// <summary>The rules never depend on the music.</summary>
    [Fact]
    public void WithoutMusicTheGameGoesTheSameWay()
    {
        folder.DrawArea(FightRows);
        List<(Vector2 Feet, int HitsLeft, int EnemyCount)> withMusic = PlayAndWatch();
        folder.Change("music.json", "\"volume\": 0.8", "\"volume\": 0");
        folder.Change("music.json", "\"fight\": \"combat\"", "\"fight\": \"exploration\"");
        folder.Change("music.json", "\"hit\": \"failure\",", string.Empty);
        folder.Change("music.json", "\"beaten\": \"playerDeath\",", string.Empty);

        Assert.Equal(withMusic, PlayAndWatch());

        List<(Vector2 Feet, int HitsLeft, int EnemyCount)> PlayAndWatch()
        {
            using HeadlessGame<DeepSettGame> game = StartPlaying();
            List<(Vector2 Feet, int HitsLeft, int EnemyCount)> moments = [];
            game.Play(
                File.ReadAllText(Path.Combine(TestData.Recordings, "fight.txt")),
                afterStep: () => moments.Add((game.Game.Hero.Feet, game.Game.Hero.HitsLeft, game.Game.Run.Enemies.All.Count)));
            return moments;
        }
    }

    [Fact]
    public void TheVillageSongStartsAtTheTitleAndGoesOnThroughMenus()
    {
        using HeadlessGame<DeepSettGame> game = HeadlessGame.Start(start => new DeepSettGame(start));

        game.Play("wait 60 steps\npress menu-select\nwait 60 steps\npress pause\nwait 60 steps\npress pause\npress inventory\nwait 10 steps");

        PlayedSound song = Assert.Single(game.PlayedSounds, sound => sound.IsMusic);
        Assert.Equal((Village, 1, 0.5f), (song.File, song.Step, song.Volume));
        Assert.Equal("exploration", GetMusicValue(game, "state"));
    }

    [Fact]
    public void ReadingTheDataAgainStartsTheSongAnewAndWithTheNewVolume()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        folder.Change("music.json", "\"volume\": 0.8", "\"volume\": 0.7");

        game.Play("press read-data-again");

        Assert.Equal([0.8f, 0.7f], game.PlayedSounds.Where(sound => sound.IsMusic).Select(sound => sound.Volume));
    }

    [Fact]
    public void TheVolumeOfTheMusicCanBeSetInBothMenus()
    {
        using HeadlessGame<DeepSettGame> game = Start();
        float before = game.Game.MusicVolume;
        int sounds = game.Game.Flow.Settings.Current.EffectsVolume;

        // The second line of both menus.
        game.Play("press menu-down\npress menu-left");
        Assert.Equal("Music", game.Game.Flow.Menu!.SelectedItem.Text);
        float afterTitle = game.Game.MusicVolume;
        game.Play("press menu-up\npress menu-select\npress pause\npress menu-down\npress menu-left");
        Assert.Equal("Music", game.Game.Flow.Menu!.SelectedItem.Text);

        Assert.True(afterTitle < before);
        Assert.True(game.Game.MusicVolume < afterTitle);
        Assert.Equal(game.Game.Flow.Settings.Current.MusicLoudness, game.Game.MusicVolume);
        Assert.Equal(sounds, game.Game.Flow.Settings.Current.EffectsVolume);
    }

    [Theory]
    [InlineData("\"forest\": \"songs/forest.song\",", "", "The place 'forest' has no song")]
    [InlineData("\"forest\": \"songs/forest.song\",", "\"forest\": \"songs/forest.song\", \"moon\": \"songs/forest.song\",", "There is no place 'moon'")]
    [InlineData("\"badger\": \"boss\"", "\"badger\": \"bos\"", "has no state 'bos'")]
    public void AMistakeIsFoundWhenTheGameStarts(string right, string wrong, string expected)
    {
        folder.Change("music.json", right, wrong);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => HeadlessGame.Start(start => new DeepSettGame(start), data: folder.Data));

        Assert.Contains("music.json", mistake.Message, StringComparison.Ordinal);
        Assert.Contains(expected, mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>A new moment must be given a tune, or be left out in the file on purpose.</summary>
    [Fact]
    public void EveryMomentAndMoodIsDecided()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        MusicFile file = data.Read(MusicFile.FileName, MusicFile.Format);

        Assert.All(Enum.GetValues<MusicMoment>(), moment => Assert.NotNull(MusicPlayer.FindStinger(file.Stingers, moment)));
        Assert.Equal(["exploration", "combat", "boss"], Enum.GetValues<MusicMood>().Select(mood => MusicPlayer.FindState(file.States, mood)));
    }

    private static IReadOnlyList<string> Listen(HeadlessGame<DeepSettGame> game, string script)
    {
        MusicListener listener = new();
        game.Play(script, afterStep: () => listener.Listen(game.Game));
        return listener.Requests;
    }

    private static string? GetMusicValue(HeadlessGame<DeepSettGame> game, string name)
    {
        using System.Text.Json.JsonDocument state = System.Text.Json.JsonDocument.Parse(game.GetState().ToJson());
        return state.RootElement.GetProperty("music").GetProperty(name).GetString();
    }

    /// <summary>The first area is in the forest, and the second one in the burrow.</summary>
    private void DrawTwoPlaces(params string[] firstRows)
    {
        folder.DrawTwoAreas(firstRows.Length > 0 ? firstRows : ["S..A....E"], ["S..A....E"]);
        folder.Change("areas/second.json", "\"place\": \"forest\"", "\"place\": \"burrow\"");
    }

    private HeadlessGame<DeepSettGame> Start()
    {
        return HeadlessGame.Start(start => new DeepSettGame(start), data: folder.Data);
    }

    private HeadlessGame<DeepSettGame> StartPlaying()
    {
        HeadlessGame<DeepSettGame> game = Start();
        game.Play("press menu-select");
        return game;
    }
}
