// 261227_code
// 261227_documentation
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Balance;
using Shvlchck.Games.TurnedEarth.Balance.Files;
using Shvlchck.Games.TurnedEarth.Balance.Players;
using Shvlchck.Games.TurnedEarth.Balance.Playing;
using Shvlchck.Games.TurnedEarth.Balance.Saving;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Balance;

/// <summary>Saves a battle, reads it again and lets the game show it.</summary>
public sealed class SavedBattleTests
{
    private const int StepsFromStart = 2;
    private const int Number = 3;

    private static readonly Contest Contest = new("orchard-beginner-easy", SmallBattles.Real.Battles[0], PlayerRole.Beginner, PlayerRole.Beginner);

    public static TheoryData<string> Texts { get; } =
        ["go 0 5,7", "strike 0 6", "dig 0 5,7 5,8", "feed 3 1", "whistle 4 1", "finish 2", "charge 5 6,1", "burrow 5 3,4", "deed 5", "end turn"];

    [Theory]
    [MemberData(nameof(Texts))]
    public void EveryCommandBecomesATextAndBack(string text)
    {
        BattleCommand? command = CommandText.Read(text);

        Assert.NotNull(command);
        Assert.Equal(text, CommandText.Write(command.Value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("go 0")]
    [InlineData("go 0 5")]
    [InlineData("go 0 5,7 5,8")]
    [InlineData("dig 0 5,7")]
    [InlineData("strike 0 5,7")]
    [InlineData("finish 2 1")]
    [InlineData("charge 5")]
    [InlineData("burrow 5 3,4 5,6")]
    [InlineData("deed 5 1,1")]
    [InlineData("jump 0 5,7")]
    [InlineData("go 0 99999999999,7")]
    public void AnythingElseIsNoCommand(string text)
    {
        Assert.Null(CommandText.Read(text));
    }

    [Fact]
    public void ASavedBattleIsTheSameAfterReadingIt()
    {
        (PlayedBattle played, IReadOnlyList<BattleCommand> commands) = Play();
        PlayerFiles folder = PlayerFiles.InMemory();
        folder.Write("battle.json", SavedBattle.ToFile(Contest, Number, commands), SavedBattleFile.Format);

        RecordedBattle recorded = SavedBattle.ToRecording(folder.Read("battle.json", SavedBattleFile.Format)!, Contest, StepsFromStart);

        Assert.Equal(commands, recorded.Commands);
        Battle battle = new(recorded.Setup);
        BattleRules rules = new(recorded.Setup);

        foreach (BattleCommand command in recorded.Commands)
        {
            rules.Do(battle, command);
        }

        Assert.Equal(played.Winner, battle.Winner);
    }

    [Fact]
    public void ABattleThatTheRulesNoLongerAllowSaysSo()
    {
        SavedBattleFile file = SavedBattle.ToFile(Contest, Number, []);

        Assert.Contains("does not exist", FindMistake(file with { Commands = ["fly 1"] }));
        Assert.Contains("do not allow 'go 0 19,13'", FindMistake(file with { Commands = ["go 0 19,13"] }));
    }

    /// <summary>The game shows the same battle to its end, and nobody can disturb it.</summary>
    [Fact]
    public void TheGameShowsTheWholeBattle()
    {
        (PlayedBattle played, IReadOnlyList<BattleCommand> commands) = Play();
        RecordedBattle recorded = new(BattlePlay.CreateSetup(Contest, Number, StepsFromStart), commands, "It is over.");
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, battleName: null, recorded));
        game.Play("press lead-both-sides\npress next\npress finish\npress end-turn");
        Assert.Equal(Battle.Nobody, game.Game.Desk.Commander.Chosen);

        for (int step = 0; step < 2000 && game.Game.Desk.Commander.Battle.Winner is null && !game.Game.Desk.IsRecordingOver; step++)
        {
            game.Play("hold choose for 30 steps");
        }

        Battle shown = game.Game.Desk.Commander.Battle;
        Assert.Equal((played.Winner, played.Round), (shown.Winner, shown.Winner is null ? played.Round : shown.Round));
        Assert.Equal(played.VillagerHeartsLeft, CountHearts(shown, Side.Villagers));
        Assert.Equal(played.RaiderHeartsLeft, CountHearts(shown, Side.Raiders));
    }

    [Fact]
    public void ARecordingWithoutAVictorySaysWhatItWas()
    {
        BattleSetup setup = BattlePlay.CreateSetup(Contest, Number, StepsFromStart);
        RecordedBattle recorded = new(setup, [BattleCommand.EndTurn, BattleCommand.EndTurn], "It is over.");
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, battleName: null, recorded));

        game.Play("wait 600 steps");

        Assert.True(game.Game.Desk.IsRecordingOver);
        Assert.Equal((GameScreen.Playing, "It is over."), (game.Game.Flow.Screen, game.Game.Notice?.Text));

        game.Play("press read-data-again\nwait 2 steps");
        Assert.False(game.Game.Desk.IsRecordingOver);
        using JsonDocument state = JsonDocument.Parse(game.GetState().ToJson());
        Assert.Equal(1, state.RootElement.GetProperty("battle").GetProperty("round").GetInt32());
    }

    [Theory]
    [InlineData("", "Report")]
    [InlineData("--battles 100 --only orchard --cores 3", "Report")]
    [InlineData("list", "List")]
    [InlineData("watch battle.json", "Watch")]
    [InlineData("watch orchard-careful 12", "Watch")]
    [InlineData("save orchard-careful 12 --output here", "Save")]
    [InlineData("pictures orchard-careful 12", "Pictures")]
    public void TheArgumentsSayWhatToDo(string line, string expected)
    {
        Assert.Equal(expected, BalanceArguments.Parse(Split(line))?.Task.ToString());
    }

    [Theory]
    [InlineData("play")]
    [InlineData("save orchard-careful")]
    [InlineData("save orchard-careful 0")]
    [InlineData("--battles")]
    [InlineData("--battles many")]
    [InlineData("--unknown 1")]
    public void WrongArgumentsAreRefused(string line)
    {
        Assert.Null(BalanceArguments.Parse(Split(line)));
    }

    private static string[] Split(string line)
    {
        return line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private static (PlayedBattle Result, IReadOnlyList<BattleCommand> Commands) Play()
    {
        return BattlePlay.Play(Contest, Number, StepsFromStart, SmallBattles.Real.Players);
    }

    private static string FindMistake(SavedBattleFile file)
    {
        return Assert.Throws<ShvlchckException>(() => SavedBattle.ToRecording(file, Contest, StepsFromStart)).Message;
    }

    private static int CountHearts(Battle battle, Side side)
    {
        return Enumerable.Range(0, battle.PieceCount).Where(piece => battle.GetSide(piece) == side).Sum(piece => battle.GetPiece(piece).Hearts);
    }
}
