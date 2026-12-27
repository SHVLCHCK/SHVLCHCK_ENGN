// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Games.TurnedEarth.Saving;
using Shvlchck.TurnPlanning;

namespace Shvlchck.TurnedEarth.Tests.Saving;

/// <summary>A saved battle must go on exactly as if nobody had quit.</summary>
public sealed class BattleSnapshotTests
{
    /// <summary>More than any battle of the game lasts.</summary>
    private const int MostRounds = 20;

    [Theory]
    [InlineData("battles/orchard.json", "Easy")]
    [InlineData("battles/mill.json", "Normal")]
    [InlineData("battles/burrow.json", "Easy")]
    [InlineData("battles/burrow.json", "Hard")]
    public void ABattleContinuedFromAnyRoundEndsAsWithoutStopping(string battleName, string level)
    {
        GameFiles files = ReadFiles(battleName, Enum.Parse<ComputerLevel>(level));
        List<BattleSaveFile> saves = [];
        Battle whole = Start(files);
        PlayToTheEnd(files, whole, CreateRaiders(files, whole), saves);

        Assert.NotEmpty(saves);

        foreach (BattleSaveFile save in saves)
        {
            SavedRound saved = save.Round!;
            Battle? restored = BattleSnapshot.Restore(files.Battle, saved);
            Assert.NotNull(restored);
            ComputerPlayer raiders = CreateRaiders(files, restored);
            BattleSnapshot.RestoreNotes(raiders.Notes, saved);

            PlayToTheEnd(files, restored, raiders, saves: null, saved.Seed);

            Assert.True(restored.IsSameAs(whole), $"Continued from round {saved.Number}, {battleName} ends differently.");
        }
    }

    [Fact]
    public void ASavedBattleSurvivesBeingWrittenAndRead()
    {
        GameFiles files = ReadFiles("battles/burrow.json", ComputerLevel.Normal);
        List<BattleSaveFile> saves = [];
        Battle whole = Start(files);
        PlayToTheEnd(files, whole, CreateRaiders(files, whole), saves);
        BattleSaveFile written = saves[^1];
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        playerFiles.Write(BattleSaveFile.FileName, written, BattleSaveFile.Format);
        BattleSaveFile read = playerFiles.Read(BattleSaveFile.FileName, BattleSaveFile.Format)!;

        Battle before = BattleSnapshot.Restore(files.Battle, written.Round!)!;
        Battle after = BattleSnapshot.Restore(files.Battle, read.Round!)!;
        Assert.True(before.IsSameAs(after));
        Assert.Equal((written.Battle, written.Round!.Seed), (read.Battle, read.Round!.Seed));
        Assert.Equal(written.Round.NotedRounds, read.Round.NotedRounds);
        Assert.Equal(written.Round.Sightings, read.Round.Sightings);
    }

    [Fact]
    public void ASavedBattleThatDoesNotFitIsRefused()
    {
        GameFiles files = ReadFiles("battles/orchard.json", ComputerLevel.Normal);
        List<BattleSaveFile> saves = [];
        Battle whole = Start(files);
        PlayToTheEnd(files, whole, CreateRaiders(files, whole), saves);
        SavedRound saved = saves[0].Round!;

        Assert.Null(BattleSnapshot.Restore(files.Battle, saved with { Columns = saved.Columns + 1 }));
        Assert.Null(BattleSnapshot.Restore(files.Battle, saved with { Pieces = [] }));
        Assert.Null(BattleSnapshot.Restore(files.Battle, saved with { Earth = [.. saved.Earth.Select(_ => 99)] }));
        Assert.Null(BattleSnapshot.Restore(files.Battle, saved with { Pieces = [.. saved.Pieces.Select(piece => piece with { Column = -5 })] }));
    }

    /// <summary>Each of these could be read, and stopped the game or the badger some turns later.</summary>
    [Fact]
    public void APlaceOrPersonThatIsImpossibleIsRefused()
    {
        GameFiles files = ReadFiles("battles/burrow.json", ComputerLevel.Normal);
        int badger = files.Battle.Badger;
        SavedRound saved = CreateRoundWithCharge(files);
        SavedAnnouncement charge = saved.Announced;
        SavedAnnouncement burst = charge with { Deed = AnnouncedDeed.Burst, Steps = 0 };
        Assert.NotNull(BattleSnapshot.Restore(files.Battle, saved));
        Assert.NotNull(BattleSnapshot.Restore(files.Battle, ChangePiece(saved, badger, piece => piece with { IsUnderground = true }) with { Announced = burst }));

        SavedRound[] impossible =
        [
            saved with { Announced = charge with { Column = saved.Columns } },
            saved with { Announced = charge with { Steps = 1000 } },
            saved with { Announced = charge with { Size = charge.Size + 1 } },
            saved with { Announced = burst },
            ChangePiece(saved, badger, piece => piece with { IsUnderground = true }),
            ChangePiece(saved, badger, piece => piece with { IsUnderground = true }) with { Announced = burst with { Row = -1 } },
            ChangePiece(saved, 0, piece => piece with { IsUnderground = true }),
            ChangePiece(saved, 0, piece => piece with { TurnsStuck = 1 }),
            ChangePiece(saved, 0, piece => piece with { IsWaiting = true }),
            ChangePiece(saved, 0, piece => piece with { ColumnBefore = saved.Columns }),
            ChangePiece(saved, 0, piece => piece with { Column = saved.Pieces[1].Column, Row = saved.Pieces[1].Row }),
        ];

        Assert.All(impossible, round => Assert.Null(BattleSnapshot.Restore(files.Battle, round)));
    }

    [Fact]
    public void WhatOnlyTheBadgerDoesIsRefusedWithoutIt()
    {
        GameFiles files = ReadFiles("battles/orchard.json", ComputerLevel.Normal);
        Battle battle = Start(files);
        SavedRound saved = BattleSnapshot.Capture(battle, CreateRaiders(files, battle).Notes, seed: 1);
        Assert.NotNull(BattleSnapshot.Restore(files.Battle, saved));

        Assert.Null(BattleSnapshot.Restore(files.Battle, saved with { Announced = saved.Announced with { Deed = AnnouncedDeed.Charge } }));
        Assert.Null(BattleSnapshot.Restore(files.Battle, saved with { Cloud = new SavedCloud { Column = 0, Row = 0, Size = 9, LastRound = 9 } }));
    }

    /// <summary>The rest of the battle is good, so only the sightings are forgotten.</summary>
    [Fact]
    public void ASightingThatIsImpossibleIsLeftOut()
    {
        GameFiles files = ReadFiles("battles/mill.json", ComputerLevel.Normal);
        Battle battle = Start(files);
        SavedSighting good = new() { Piece = 0, Column = 0, Row = 0 };
        SavedRound saved = BattleSnapshot.Capture(battle, CreateRaiders(files, battle).Notes, seed: 1);
        SavedRound damaged = saved with
        {
            Sightings =
            [
                good,
                good with { Piece = 1, Row = saved.Rows },
                good with { Piece = 2, Column = -1 },
                good with { Piece = saved.Pieces.Count },
            ],
        };
        SideNotes notes = CreateRaiders(files, BattleSnapshot.Restore(files.Battle, damaged)!).Notes;

        BattleSnapshot.RestoreNotes(notes, damaged);

        Assert.Equal([0], notes.LastPlacesByNumber.Keys);
    }

    /// <summary>Saves the first round of a battle in which the badger has announced a charge.</summary>
    private static SavedRound CreateRoundWithCharge(GameFiles files)
    {
        Battle battle = Start(files);
        List<BattleCommand> announcements = [];
        Badgers.AddAnnouncements(battle, announcements);
        BattleCommand charge = announcements.First(command => command.Kind == CommandKind.AnnounceCharge);
        battle.Announce(Badgers.FindChargeTo(battle, charge.Place));
        return BattleSnapshot.Capture(battle, CreateRaiders(files, battle).Notes, seed: 1);
    }

    private static SavedRound ChangePiece(SavedRound saved, int number, Func<SavedPiece, SavedPiece> change)
    {
        return saved with { Pieces = [.. saved.Pieces.Select((piece, index) => index == number ? change(piece) : piece)] };
    }

    private static GameFiles ReadFiles(string battleName, ComputerLevel level)
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        return GameFiles.Read(data, battleName, level);
    }

    private static Battle Start(GameFiles files)
    {
        return new Battle(files.Battle);
    }

    private static ComputerPlayer CreateRaiders(GameFiles files, Battle battle)
    {
        return new ComputerPlayer(
            new SideView(battle, Side.Raiders), files.Planning.ToJudgeSettings(), files.Planning.SituationsPerStep, new RandomNumbers(0));
    }

    /// <summary>
    /// Plays both sides as the game does: the raiders remember from turn to turn, and their random numbers begin anew from a seed at the
    /// start of each round. The villagers remember nothing, like a player who has just come back.
    /// </summary>
    /// <param name="files">What is played with.</param>
    /// <param name="battle">The battle, at the start of a turn of the villagers.</param>
    /// <param name="raiders">Who leads the raiders.</param>
    /// <param name="saves">Where each start of a round is written down, or null.</param>
    /// <param name="seed">The seed of the round that the battle is in, or null for the first one.</param>
    private static void PlayToTheEnd(GameFiles files, Battle battle, ComputerPlayer raiders, List<BattleSaveFile>? saves, int? seed = null)
    {
        BattleRules rules = new(battle.Setup);
        TurnPlannerSettings settings = files.Planning.GetPlannerSettings(ComputerLevel.Easy);
        bool isContinued = seed is not null;
        int roundSeed = seed ?? 1;

        while (battle.Winner is null && battle.Round <= MostRounds)
        {
            if (!isContinued)
            {
                saves?.Add(new BattleSaveFile
                {
                    Battle = files.BattleName,
                    BuiltLevel = ComputerLevel.Normal,
                    ShownRules = [],
                    Round = BattleSnapshot.Capture(battle, raiders.Notes, roundSeed),
                });
            }

            isContinued = false;
            raiders.UseRandom(new RandomNumbers(roundSeed));
            PlayVillagers(files, battle, rules, settings, raiders);
            PlayRaiders(battle, rules, settings, raiders);
            roundSeed = (roundSeed * 31) + 7;
        }
    }

    private static void PlayVillagers(GameFiles files, Battle battle, BattleRules rules, TurnPlannerSettings settings, ComputerPlayer raiders)
    {
        if (battle.Winner is not null || battle.Turn != Side.Villagers)
        {
            return;
        }

        ComputerPlayer villagers = new(
            new SideView(battle, Side.Villagers), files.Planning.ToJudgeSettings(), files.Planning.SituationsPerStep,
            new RandomNumbers(battle.Round));

        foreach (BattleCommand command in Plan(villagers, battle, settings))
        {
            rules.Do(battle, command);
            raiders.Watch(new SideView(battle, Side.Raiders));
        }
    }

    private static void PlayRaiders(Battle battle, BattleRules rules, TurnPlannerSettings settings, ComputerPlayer raiders)
    {
        if (battle.Winner is not null || battle.Turn != Side.Raiders)
        {
            return;
        }

        foreach (BattleCommand command in Plan(raiders, battle, settings))
        {
            rules.Do(battle, command);
        }
    }

    private static IReadOnlyList<BattleCommand> Plan(ComputerPlayer player, Battle battle, TurnPlannerSettings settings)
    {
        player.BeginTurn(battle, settings);

        while (!player.IsReady)
        {
            player.Think();
        }

        return player.Commands;
    }
}
