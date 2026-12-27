// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Music;

namespace Shvlchck.TurnedEarth.Tests.Playback;

/// <summary>Which states and short tunes the game asks the song for.</summary>
public sealed class MusicTests
{
    private const string Burrow = "battles/burrow.json";
    private const float StepSeconds = 1f / 60f;
    private const string SkipAll = "press back\nwait 1 step";

    private sealed record Request(long Step, string? State, SongStinger? Stinger);

    [Fact]
    public void TheTitleAndTheTalkPlayTheMenusAndTheBattleThePlanning()
    {
        using HeadlessGame<TurnedEarthGame> game = StartAtTheTitle();
        List<Request> heard = [];

        Play(game, "press menu-select\nwait 1 step\npress menu-select\nwait 120 steps", heard);
        Assert.Empty(heard);
        Play(game, SkipAll, heard);

        Assert.Equal(["planning"], States(heard));
        Assert.Contains("\"music\"", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheRaidersTurnHasItsOwnMusicWhichStaysForTwoBars()
    {
        using HeadlessGame<TurnedEarthGame> game = StartAtTheTitle();
        Play(game, $"press menu-select\nwait 1 step\npress menu-select\nwait 1 step\n{SkipAll}", []);
        List<Request> heard = [];

        Play(game, "press end-turn\npress end-turn\nwait 900 steps", heard);

        Assert.Equal(["raiders", "planning"], States(heard));
        float seconds = (heard[1].Step - heard[0].Step) * StepSeconds;
        Assert.True(seconds >= TestFiles.Game.Music.LeastSecondsOfRaiders - StepSeconds, $"It lasted {seconds} seconds.");
    }

    [Fact]
    public void ATurnThatIsSkippedAtOnceDoesNotChangeTheMusic()
    {
        using HeadlessGame<TurnedEarthGame> game = StartAtTheTitle();
        Play(game, $"press menu-select\nwait 1 step\npress menu-select\nwait 1 step\n{SkipAll}", []);
        List<Request> heard = [];

        Play(game, "press end-turn\npress end-turn\nwait 3 steps\npress end-turn\nwait 120 steps", heard);

        Assert.False(game.Game.Desk.IsWatching);
        Assert.Empty(heard);
    }

    [Fact]
    public void APauseSoundsLikeTheMenus()
    {
        using HeadlessGame<TurnedEarthGame> game = StartAtTheTitle();
        Play(game, $"press menu-select\nwait 1 step\npress menu-select\nwait 1 step\n{SkipAll}", []);
        List<Request> heard = [];

        Play(game, "press pause\nwait 5 steps\npress menu-back\nwait 5 steps", heard);

        Assert.Equal(["menus", "planning"], States(heard));
    }

    [Fact]
    public void ARecordedBattleWithTheBadgerAsksForItsStatesAndStingers()
    {
        // The heroine throws earth from a ditch into the upper hole, and the badger then charges into that ditch.
        BattleCommand[] commands =
        [
            BattleCommand.EndTurn, BattleCommand.AnnounceCharge(1, new GridPlace(10, 10)),
            BattleCommand.Dig(0, new GridPlace(13, 11), new GridPlace(11, 11)), BattleCommand.CarryOut(1),
        ];
        using HeadlessGame<TurnedEarthGame> game = StartRecorded(commands, new GridPlace(12, 11), new GridPlace(16, 10));
        List<Request> heard = [];

        Play(game, "wait 1500 steps", heard);

        Assert.Equal(["badger planning", "badger", "badger planning"], States(heard).Take(3));
        Assert.Equal([SongStinger.BossAppears, SongStinger.PuzzleSolved, SongStinger.PuzzleSolved], Stingers(heard));
    }

    [Fact]
    public void AWonBattlePlaysItsTuneThenTheOutroAndTheNextBattleBeginsAgain()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = TurnedEarthGameTests.StartWonBattle(folder);
        List<Request> heard = [];

        Play(game, "wait 90 steps", heard);

        Assert.Equal(GameScreen.BattleOver, game.Game.Flow.Screen);
        Assert.Equal([SongStinger.Victory], Stingers(heard));
        Assert.False(game.Game.Music.IsEndAsked);
        Play(game, "wait 900 steps", heard);
        Assert.True(game.Game.Music.IsEndAsked);

        Play(game, "press menu-select\nwait 5 steps", heard);

        Assert.False(game.Game.Music.IsEndAsked);
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void ALostBattlePlaysAGentleTune()
    {
        using HeadlessGame<TurnedEarthGame> game = StartRecorded(
            [BattleCommand.EndTurn], new GridPlace(12, 11), new GridPlace(16, 10));
        List<Request> heard = [];
        Battle battle = game.Game.Desk.Commander.Battle;

        game.Game.Music.EndBattle(game.Game.Desk, isWon: false);
        game.Play("wait 1 step");

        Assert.Equal(SongStinger.GameOver, game.Game.Music.RequestedStinger);
        Assert.Null(battle.Winner);
    }

    [Fact]
    public void TheWonAndLostSoundsPlayOnlyWithoutMusic()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = TurnedEarthGameTests.StartWonBattle(folder);

        game.Play("wait 90 steps");

        Assert.DoesNotContain(game.PlayedSounds, sound => sound.File == TestFiles.Game.Sounds.Won.File);
    }

    [Fact]
    public void AStateThatTheSongDoesNotHaveIsAMistake()
    {
        MusicFile file = TestFiles.Game.Music with { States = TestFiles.Game.Music.States with { Badger = "honey" } };

        string mistake = Assert.Single(file.FindMistakes(["menus", "planning", "raiders", "badger planning"]));

        Assert.Contains("'honey'", mistake, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSongHasEveryStateThatTheFileNames()
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        Song song = Song.Load(data, TestFiles.Game.Music.Song);

        Assert.Empty(TestFiles.Game.Music.FindMistakes(song.StateNames));
    }

    private static HeadlessGame<TurnedEarthGame> StartAtTheTitle()
    {
        return HeadlessGame.Start(start => new TurnedEarthGame(start), playerFiles: PlayerFiles.InMemory());
    }

    private static HeadlessGame<TurnedEarthGame> StartRecorded(BattleCommand[] commands, GridPlace heroine, GridPlace badger)
    {
        BattleSetup setup = TestFiles.Read(TestFiles.GameFolder, Burrow).Battle;
        BattlePiece[] pieces =
        [
            setup.Pieces.First(piece => piece.Kind.Key == "heroine") with { Start = heroine, ComesInRound = null },
            setup.Pieces.First(piece => piece.Kind.Key == "badger") with { Start = badger, ComesInRound = null },
        ];
        RecordedBattle recorded = new(setup with { Pieces = pieces }, commands, "It is over.") { BattleFile = Burrow };
        return HeadlessGame.Start(start => new TurnedEarthGame(start, battleName: null, recorded));
    }

    private static void Play(HeadlessGame<TurnedEarthGame> game, string script, List<Request> heard)
    {
        game.Play(script, afterStep: () =>
        {
            var music = game.Game.Music;

            if (music.RequestedState is not null || music.RequestedStinger is not null)
            {
                heard.Add(new Request(game.StepCount, music.RequestedState, music.RequestedStinger));
            }
        });
    }

    private static string[] States(List<Request> heard)
    {
        return [.. heard.Select(request => request.State).OfType<string>()];
    }

    private static SongStinger[] Stingers(List<Request> heard)
    {
        return [.. heard.Select(request => request.Stinger).OfType<SongStinger>()];
    }
}
