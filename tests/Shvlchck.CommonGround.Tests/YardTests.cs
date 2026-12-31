// 261230_code
// 261230_documentation
using System.Diagnostics;
using Shvlchck.Battles;
using Shvlchck.BattleViews;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Games.CommonGround.Yard;
using Shvlchck.Grids;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The battle in the yard, with and without the picture around it.</summary>
public sealed class YardTests(ITestOutputHelper output)
{
    private const int BattlesPerLevel = 20;
    private const float StepSeconds = 1f / 60f;

    [Fact]
    public void TheYardIsAFightInTheTurnOfTheOthersAndHasNoResult()
    {
        using HeadlessGame<CommonGroundGame> game = HeadlessGame.Start(
            start => new CommonGroundGame(start, CornerList.Find("yard")));
        YardCorner corner = (YardCorner)game.Game.Corner!;
        game.Play("press choose\nwait 120 steps");
        Assert.Equal("calm", game.Game.Music.Mood);

        game.Play("press end-turn\nwait 60 steps");
        Assert.True(corner.Field.IsRaidersTurn);
        Assert.Equal("fight", game.Game.Music.Mood);

        // Only with the green or the hillside. They have lists of results, and the yard has none.
        Assert.Null(((ICorner)corner).Result);
    }

    /// <summary>Somebody who knows the aim, but thinks only of the next action, wins now and then on every level, and rarely loses on easy.</summary>
    [Theory]
    [InlineData(BattleLevel.Easy, 16)]
    [InlineData(BattleLevel.Normal, 5)]
    [InlineData(BattleLevel.Hard, 1)]
    public void ASimplePlayerCanWin(BattleLevel level, int leastWins)
    {
        int wins = 0;
        double longestMilliseconds = 0;
        int mostSteps = 0;

        for (int seed = 0; seed < BattlesPerLevel; seed++)
        {
            YardField field = CreateField(seed, level);
            RandomNumbers random = new(seed);
            int stepsOfThinking = 0;

            while (field.Battle.End == BattleEnd.None)
            {
                if (field.Turns.Chooser.IsTurn)
                {
                    SimpleYardPlayer.PlayTurn(field.Battle, random);
                }

                long start = Stopwatch.GetTimestamp();
                field.Step(default, StepSeconds, isShowing: false);
                longestMilliseconds = Math.Max(longestMilliseconds, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                stepsOfThinking = field.Turns.IsThinking ? stepsOfThinking + 1 : 0;
                mostSteps = Math.Max(mostSteps, stepsOfThinking);
            }

            wins += field.Battle.Winner == BattleSide.Heroes ? 1 : 0;
        }

        output.WriteLine(
            $"{level}: won {wins} of {BattlesPerLevel}. The longest thinking took {mostSteps} steps, and the longest step {longestMilliseconds:F1} ms.");
        Assert.InRange(wins, leastWins, BattlesPerLevel);

        // Two seconds of thinking would feel like a break. How long a step takes depends on the computer, so it is only written down.
        Assert.InRange(mostSteps, 0, 120);
    }

    [Fact]
    public void WhoeverDoesNothingLosesTheBaker()
    {
        foreach (BattleLevel level in Enum.GetValues<BattleLevel>())
        {
            YardField field = CreateField(seed: 1, level);

            while (field.Battle.End == BattleEnd.None)
            {
                field.Step(new YardWish(new BattleChooserInput { EndsTurn = true }, 0), StepSeconds, isShowing: false);
            }

            Assert.Equal(BattleEnd.ProtectedIsOut, field.Battle.End);
        }
    }

    [Fact]
    public void ABattleIsPlayedWithKeysUntilItIsLostAndBeginsAgain()
    {
        using HeadlessGame<CommonGroundGame> game = HeadlessGame.Start(start => new CommonGroundGame(start, CornerList.Find("yard")));
        game.Play("wait 5 steps\npress more\nwait 2 steps\npress choose\nwait 5 steps");
        YardField field = ((YardCorner)game.Game.Corner!).Field;
        Assert.Equal((BattleLevel.Hard, false), (field.Battle.Level, field.IsChoosingLevel));

        // The heroine goes a tile, takes it back, and braces.
        while (field.Turns.Chooser.Fighter?.Name != "heroine")
        {
            game.Play("press next-person\nwait 1 step");
        }

        GridPlace start = field.Turns.Chooser.Fighter!.Area.Place;
        game.Play("press move-left\nwait 1 step\npress choose\nwait 60 steps");
        Assert.Equal(start with { Column = start.Column - 1 }, field.Turns.Chooser.Fighter!.Area.Place);
        Assert.Contains("Heroine", game.GetState().ToJson(), StringComparison.Ordinal);
        game.Play("press back\nwait 60 steps");
        Assert.Equal(start, field.Turns.Chooser.Fighter!.Area.Place);
        game.Play("press next-person\npress next-person\npress next-person\npress more\nwait 1 step");
        Assert.Contains("brace", game.GetState().ToJson(), StringComparison.Ordinal);
        game.Play("press choose\nwait 60 steps");
        Assert.NotEmpty(field.Battle.Fighters.Single(fighter => fighter.Name == "heroine").Conditions);

        for (int tries = 0; tries < 200 && field.Battle.End == BattleEnd.None; tries++)
        {
            game.Play("press end-turn\nwait 30 steps");
        }

        Assert.Equal(BattleSide.Enemies, field.Battle.Winner);
        game.Play("wait 300 steps");
        Assert.True(field.IsChoosingLevel);
        Assert.Contains("They got the baker", game.GetState().ToJson(), StringComparison.Ordinal);
        game.Play("press choose\nwait 5 steps");
        Assert.Equal((BattleEnd.None, false), (field.Battle.End, field.IsChoosingLevel));
    }

    [Fact]
    public void EverythingHasANameATextAndAPicture()
    {
        using GameData data = GameData.OpenFolder(DataFolder);
        YardLook look = data.Read(YardLook.FileName, YardLook.Format);
        FightersFile fighters = FightersFile.Load(data, YardField.FightersFileName);
        Assert.Equal(fighters.Fighters.Keys.Order(), look.Battle.Figures.Keys.Order());
        Assert.Equal(fighters.Conditions!.Keys.Order(), look.Battle.Conditions.Keys.Order());
        Assert.Equal(fighters.Actions.Keys.Order(), look.Sounds.Battle.Actions.Keys.Order());
        Assert.Equal(GetKeys<BattleRefusal>(), look.Texts.Refusals.Keys.Order());
        Assert.Equal(GetKeys<BattleEnd>(), look.Texts.Ends.Keys.Order());
        Assert.Equal(["easy", "hard", "normal"], look.Texts.Levels.Keys.Order());

        IEnumerable<string> actionsOfHeroes = new[] { "heroine", "beekeeper", "baker" }.SelectMany(name => fighters.GetFighter(name).Actions);
        Assert.Equal(actionsOfHeroes.Order(), look.Texts.Actions.Keys.Order());

        // Every name of an event with a sound exists.
        Assert.Empty(look.Sounds.Battle.Events.Keys.Except(Enum.GetValues<BattleEventKind>().Select(BattleWords.ToKey)));
    }

    private static string DataFolder => Path.Combine(GameFolder.Source, "data");

    private static string[] GetKeys<T>()
        where T : struct, Enum
    {
        // The first value of each means that there is nothing to say.
        return [.. Enum.GetValues<T>().Skip(1).Select(BattleWords.ToKey).Order()];
    }

    private static YardField CreateField(int seed, BattleLevel level)
    {
        using GameData data = GameData.OpenFolder(DataFolder);
        YardField field = new(data, data.Read(YardLook.FileName, YardLook.Format).Pointing, new RandomNumbers(seed));

        while (field.Battle.Level != level)
        {
            field.Step(new YardWish(default, level.CompareTo(field.Battle.Level)), StepSeconds, isShowing: false);
        }

        field.Step(new YardWish(new BattleChooserInput { IsConfirmed = true }, 0), StepSeconds, isShowing: false);
        return field;
    }
}

/// <summary>
/// Plays the villagers like somebody who knows the aim, and does what looks best right now: hit whoever is nearest to the baker, heal, and stay
/// near the baker. It never thinks about what the others will do.
/// </summary>
internal static class SimpleYardPlayer
{
    public static void PlayTurn(Battle battle, RandomNumbers random)
    {
        int round = battle.Round;

        while (battle.End == BattleEnd.None && battle.Turn == BattleSide.Heroes && battle.Round == round)
        {
            BattleFighter fighter = battle.Fighters.First(one => one.Side == BattleSide.Heroes && one.CanAct);
            (BattleCommand[] commands, _) = ListTurns(battle, fighter)
                .Select(turn => (turn, Score: Judge(battle, fighter, turn) + random.NextFloat(0f, 0.5f)))
                .MaxBy(turn => turn.Score);

            foreach (BattleCommand command in commands)
            {
                battle.Do(command);
            }
        }
    }

    private static IEnumerable<BattleCommand[]> ListTurns(Battle battle, BattleFighter fighter)
    {
        List<BattlePlace> places = [];
        battle.ListPlaces(fighter.Number, places);
        IEnumerable<BattleCommand[]> beginnings = [[], .. places.Select(place => new[] { BattleCommand.Go(fighter.Number, place.Place) })];

        foreach (BattleCommand[] beginning in beginnings)
        {
            yield return [.. beginning, BattleCommand.Finish(fighter.Number)];

            foreach (string action in fighter.Kind.Actions)
            {
                foreach (BattleFighter target in battle.Fighters)
                {
                    BattleCommand[] turn = [.. beginning, BattleCommand.Act(fighter.Number, action, target.Number)];

                    if (battle.Foresee(turn).IsAllowed)
                    {
                        yield return turn;
                    }
                }
            }
        }
    }

    private static float Judge(Battle battle, BattleFighter fighter, BattleCommand[] turn)
    {
        IReadOnlyList<BattleEffect> effects = battle.Foresee(turn).Effects;
        GridPlace baker = battle.Fighters.First(one => one.Name == "baker").Area.Place;
        float score = 0f;

        foreach (BattleEffect effect in effects)
        {
            int lost = effect.HealthBefore - effect.HealthAfter;
            bool isEnemy = battle.Fighters[effect.Fighter].Side == BattleSide.Enemies;
            score += isEnemy ? (10f * lost) + (effect.IsOut ? 15f : 0f) - effect.From.GetStepsTo(baker) : -10f * lost;
        }

        GridPlace here = effects.FirstOrDefault(effect => effect.Fighter == fighter.Number)?.To ?? fighter.Area.Place;
        BattleFighter[] others = [.. battle.Fighters.Where(one => one.Side == BattleSide.Enemies && one.IsHere)];

        // The baker keeps away from the others, and the two others keep near the baker.
        return fighter.Name == "baker"
            ? score + (others.Length > 0 ? Math.Min(others.Min(one => one.Area.Place.GetStepsTo(here)), 8) : 0)
            : score - Math.Abs(here.GetStepsTo(baker) - 3);
    }
}
