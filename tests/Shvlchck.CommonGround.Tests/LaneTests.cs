// 261230_code
// 261230_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Lane;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Games.CommonGround.Yard;
using Shvlchck.Quests;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.CommonGround.Tests;

/// <summary>Plays the lane with the keys of the real game.</summary>
public sealed class LaneTests
{
    private const int MostStepsOfAWalk = 1200;

    [Fact]
    public void AnAutomaticPlayerFinishesTheQuestThroughAllThreePlacesWithASaveInBetween()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<CommonGroundGame> game = StartFromTheTitle(files))
        {
            TalkToTheBaker(game);
            Assert.True(Field(game).Carried.Has("honey-cake"));

            // The chest stays shut before the three places are won, and says why.
            OpenAt(game, "lane-chest", rowsBelow: 1);
            Assert.False(Field(game).Places.IsOpen("lane-chest"));
            Assert.Contains("Win on the green", Field(game).Message, StringComparison.Ordinal);

            EnterAndLeave(game, "to-green", "green");
            WinTheYard(game);
        }

        // Everything is still there after closing the game.
        using HeadlessGame<CommonGroundGame> later = StartFromTheTitle(files);
        Assert.True(Field(later).Carried.Has("honey-cake"));
        Assert.Contains("won-yard", later.Game.Story.Memory.Facts);
        later.Game.Story.Win("green");
        later.Game.Story.Win("hillside");
        later.Play("wait 2 steps");

        OpenAt(later, "lane-chest", rowsBelow: 1);
        Assert.True(Field(later).Carried.Has("gate-key"));
        Assert.Contains("Gate key", Field(later).Message, StringComparison.Ordinal);

        OpenAt(later, "lane-gate", rowsBelow: -1);
        Assert.True(Field(later).Places.IsOpen("lane-gate"));

        WalkTo(later, FindMark(later, "beekeeper"), columnsAside: -1, rows: 0);
        TalkUntilTheEnd(later);

        QuestState quest = Assert.Single(Field(later).Quests.Quests);
        Assert.Equal(QuestStatus.Finished, quest.Status);
        Assert.False(Field(later).Carried.Has("honey-cake"));
    }

    [Fact]
    public void TheWayBackLeadsToWhereSheCameFrom()
    {
        using HeadlessGame<CommonGroundGame> game = StartFromTheTitle(PlayerFiles.InMemory());
        Vector2 way = FindMark(game, "to-hillside").BottomCenter;

        EnterAndLeave(game, "to-hillside", "hillside");

        Vector2 feet = Field(game).Walker.Feet;
        Assert.InRange(Vector2.Distance(feet, way), 0.1f, 3f);
        game.Play("wait 30 steps");
        Assert.Equal("lane", game.Game.Flow.Corner?.Name);
    }

    [Fact]
    public void TheQuestsOpenWithTheirKeyAndFromThePauseMenuAndLeadBack()
    {
        using HeadlessGame<CommonGroundGame> game = StartFromTheTitle(PlayerFiles.InMemory());

        game.Play("press quests\nwait 2 steps");
        Assert.Equal(GameScreen.Quests, game.Game.Flow.Screen);
        game.Play("press menu-back\nwait 2 steps");
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);

        TalkToTheBaker(game);
        game.Play("press pause\nwait 2 steps\npress menu-down\npress menu-select\nwait 2 steps");
        Assert.Equal(GameScreen.Quests, game.Game.Flow.Screen);
        string state = game.GetState().ToJson();
        Assert.Contains("\"questLines\": ", state, StringComparison.Ordinal);
        Assert.DoesNotContain("\"questLines\": 0", state, StringComparison.Ordinal);
        game.Play("press menu-back\nwait 2 steps");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
    }

    [Fact]
    public void TheStoryCanBeStartedAgain()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        using HeadlessGame<CommonGroundGame> game = StartFromTheTitle(files);
        TalkToTheBaker(game);

        game.Play("press pause\nwait 2 steps\npress menu-down\npress menu-down\npress menu-select\nwait 2 steps");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.False(Field(game).Carried.Has("honey-cake"));
        Assert.Equal(FindMark(game, "heroine").BottomCenter, Field(game).Walker.Feet);
    }

    private static HeadlessGame<CommonGroundGame> StartFromTheTitle(PlayerFiles files)
    {
        HeadlessGame<CommonGroundGame> game = HeadlessGame.Start(start => new CommonGroundGame(start), playerFiles: files);

        // The lane is the fourth line of the title screen.
        game.Play("press menu-down\npress menu-down\npress menu-down\npress menu-select\nwait 2 steps");
        Assert.Equal("lane", game.Game.Flow.Corner?.Name);
        return game;
    }

    private static LaneField Field(HeadlessGame<CommonGroundGame> game)
    {
        return Assert.IsType<LaneCorner>(game.Game.Corner).Field;
    }

    private static TileMark FindMark(HeadlessGame<CommonGroundGame> game, string name)
    {
        return Field(game).Map.Marks.First(mark => mark.Name == name);
    }

    /// <summary>Walks around the walls with the keys, to the tile beside a mark, until the way there or the corner ends.</summary>
    private static void WalkTo(HeadlessGame<CommonGroundGame> game, TileMark mark, int columnsAside, int rows)
    {
        LaneField field = Field(game);
        WayFinder ways = new(field.Map, new BoxSize { TilesWide = 0.625f, TilesHigh = 0.375f });
        ways.SetGoal(new Vector2(mark.Column + columnsAside + 0.5f, mark.Row + rows + 0.5f));

        for (int step = 0; step < MostStepsOfAWalk && game.Game.Flow.Corner?.Name == "lane"; step++)
        {
            Vector2 next = Assert.NotNull(ways.FindNextFeet(field.Walker.Feet));
            string keys = ChooseKeys(next - field.Walker.Feet);

            if (keys.Length == 0 && next == ways.GoalFeet)
            {
                // Somebody or something that stands there is walked up to, as a player does.
                string toward = ChooseKeys(new Vector2(-columnsAside, -rows));
                game.Play(toward.Length == 0 ? "wait 20 steps" : $"hold{toward} for 20 steps\nwait 20 steps");
                return;
            }

            game.Play(keys.Length == 0 ? "wait 1 step" : $"hold{keys} for 1 step");
        }

        Assert.NotEqual("lane", game.Game.Flow.Corner?.Name);
    }

    private static string ChooseKeys(Vector2 way)
    {
        StringBuilder keys = new();

        if (MathF.Abs(way.X) > 0.1f)
        {
            keys.Append(way.X > 0f ? " move-right" : " move-left");
        }

        if (MathF.Abs(way.Y) > 0.1f)
        {
            keys.Append(keys.Length > 0 ? " and" : "").Append(way.Y > 0f ? " move-up" : " move-down");
        }

        return keys.ToString();
    }

    private static void TalkToTheBaker(HeadlessGame<CommonGroundGame> game)
    {
        WalkTo(game, FindMark(game, "baker"), columnsAside: 0, rows: -1);
        TalkUntilTheEnd(game);
    }

    private static void TalkUntilTheEnd(HeadlessGame<CommonGroundGame> game)
    {
        Assert.True(Field(game).FindPersonNear() is not null, $"Nobody is near {Field(game).Walker.Feet}, {game.Game.Flow.Screen}.");
        game.Play("press use\nwait 2 steps");
        Assert.NotNull(Field(game).Box);

        for (int press = 0; press < 50 && Field(game).Box is not null; press++)
        {
            game.Play("wait 60 steps\npress use");
        }

        game.Play("wait 2 steps");
        Assert.Null(Field(game).Box);
    }

    private static void OpenAt(HeadlessGame<CommonGroundGame> game, string mark, int rowsBelow)
    {
        WalkTo(game, FindMark(game, mark), columnsAside: 0, rows: -rowsBelow);
        game.Play("press use\nwait 2 steps");
    }

    private static void EnterAndLeave(HeadlessGame<CommonGroundGame> game, string way, string corner)
    {
        WalkTo(game, FindMark(game, way), columnsAside: 0, rows: 0);
        Assert.Equal(corner, game.Game.Flow.Corner?.Name);
        Assert.True(game.Game.Flow.IsFromLane);

        // "Back to the lane" is the third line of this pause menu.
        game.Play("wait 5 steps\npress pause\nwait 2 steps\npress menu-down\npress menu-down\npress menu-select\nwait 2 steps");
        Assert.Equal("lane", game.Game.Flow.Corner?.Name);
    }

    /// <summary>Wins the battle of the yard by its rules, and waits until the game brings her back.</summary>
    private static void WinTheYard(HeadlessGame<CommonGroundGame> game)
    {
        WalkTo(game, FindMark(game, "to-yard"), columnsAside: 0, rows: 0);
        YardCorner yard = Assert.IsType<YardCorner>(game.Game.Corner);
        RandomNumbers random = new(1);

        // The easy level, which the simple player of the other tests wins.
        game.Play("wait 5 steps\npress fewer\nwait 2 steps\npress choose\nwait 5 steps");

        for (int turn = 0; turn < 600 && yard.Field.Battle.End == BattleEnd.None; turn++)
        {
            if (yard.Field.Turns.Chooser.IsTurn)
            {
                SimpleYardPlayer.PlayTurn(yard.Field.Battle, random);
            }

            game.Play("wait 30 steps");
        }

        Assert.Equal(BattleSide.Heroes, yard.Field.Battle.Winner);
        game.Play("wait 1200 steps");
        Assert.Equal("lane", game.Game.Flow.Corner?.Name);
        Assert.Contains("won-yard", game.Game.Story.Memory.Facts);
    }
}
