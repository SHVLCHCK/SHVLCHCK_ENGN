// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.DeepSett.Tests.Fighting;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Items;
using Shvlchck.Games.DeepSett.Walking;

namespace Shvlchck.DeepSett.Tests.Items;

/// <summary>
/// Plays both quests of the real game from start to end without a window, on foot. It keeps her hits full, because it tests whether
/// the quests can be finished, and not the fighting.
/// </summary>
public sealed class TestQuestTests : IDisposable
{
    private readonly GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
    private readonly HeadlessGame<DeepSettGame> game =
        HeadlessGame.Start(start => new DeepSettGame(start), playerFiles: PlayerFiles.InMemory());

    private static readonly (string Action, int Columns, int Rows)[] Directions =
        [("move-up", 0, 1), ("move-right", 1, 0), ("move-down", 0, -1), ("move-left", -1, 0)];

    public void Dispose()
    {
        game.Dispose();
        data.Dispose();
    }

    [Fact]
    public void BothQuestsCanBeFinished()
    {
        GameFiles files = GameFiles.Read(data, stepsPerSecond: 60);
        game.Play("press menu-select");
        Assert.Equal("Talk to the baker in the village. Something is wrong with the well.", SayMain(files));
        Assert.Null(SaySide(files));

        TalkTo(files, "baker");
        TalkTo(files, "smith");
        Assert.True(game.Game.Inventory!.Has("gate-key"));
        Open(files, game.Game.Run.Area.Doors.Keys.Single());
        Open(files, game.Game.Run.Area.Chests.Keys.Single());
        Assert.Equal("Take the bucket to the baker.", SayMain(files));

        TalkTo(files, "baker");
        Assert.Equal((false, true), (game.Game.Inventory!.Has("bucket"), game.Game.Inventory.Has("honey-cake")));
        Assert.Equal(files.Quests.Main!.Finished, SayMain(files));

        TalkTo(files, "grandmother");
        TalkTo(files, "grandmother");
        Assert.Equal(files.Quests.Side!.Steps[0].Says, SaySide(files));

        GoThrough(files, "to-forest", "Forest");
        Dig(files, FindMark("earth-heap"));
        Dig(files, game.Game.Run.Area.Buried.Keys.Single());
        Assert.Equal((true, 6), (game.Game.Inventory!.Has("golden-comb"), game.Game.Hero.MostHits));
        Open(files, game.Game.Run.Area.Chests.Keys.Single());
        Assert.Equal(2, game.Game.Inventory.Count("honey-cake"));

        GoThrough(files, "to-village", "Village");
        TalkTo(files, "grandmother");
        Assert.Equal(files.Quests.Side.Finished, SaySide(files));
    }

    private string? SayMain(GameFiles files)
    {
        return QuestPage.FindNextThing(files.Quests.Main!, game.Game.Playthrough!.Memory.HasFact);
    }

    private string? SaySide(GameFiles files)
    {
        return QuestPage.FindNextThing(files.Quests.Side!, game.Game.Playthrough!.Memory.HasFact);
    }

    private void TalkTo(GameFiles files, string villager)
    {
        WalkUpTo(files, FindMark(villager), () => game.Game.Run.CanTalkTo?.Mark == villager);
        game.Play("press use\nwait 5 steps");

        // "menu-up" chooses the last answer, which is the one that leads out.
        for (int press = 0; press < 100 && game.GetState().ToJson().Contains("\"isTalking\": true", StringComparison.Ordinal); press++)
        {
            game.Play("press menu-up\npress use\nwait 5 steps");
        }

        Assert.DoesNotContain("\"isTalking\": true", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    private void Open(GameFiles files, (int Column, int Row) tile)
    {
        WalkUpTo(files, tile, () => game.Game.Run.CanOpen == tile);
        game.Play("press use\nwait 10 steps");
        Assert.False(game.Game.Run.Area.IsClosed(tile.Column, tile.Row));
    }

    private void Dig(GameFiles files, (int Column, int Row) tile)
    {
        for (int tries = 0; tries < 20 && game.Game.Run.Area.CanDig(tile.Column, tile.Row); tries++)
        {
            if (game.Game.Run.Area.Map.GetShape(tile.Column, tile.Row) == Shvlchck.TileMaps.TileShape.Empty)
            {
                Walk(files, GetMiddle(tile), push: null, () => game.Game.Run.CanDig == tile);
            }
            else
            {
                WalkUpTo(files, tile, () => game.Game.Run.CanDig == tile);
            }

            game.Play("press use\nwait 60 steps");
        }

        Assert.False(game.Game.Run.Area.CanDig(tile.Column, tile.Row));
    }

    private void GoThrough(GameFiles files, string exit, string area)
    {
        Walk(files, GetMiddle(FindMark(exit)), push: null, () => game.Game.Area.Name == area);
        game.Play("wait 90 steps");
    }

    private void FightOffFollowers(GameFiles files)
    {
        PracticedPlayer player = new(game.Game.Run, files.Rules.Walk.Box);

        for (int step = 0; step < 6000 && game.Game.Run.Enemies.IsAnyoneAfterHero; step++)
        {
            game.Game.Hero.Heal(99);
            HeroInput input = player.Choose();
            string[] held =
            [
                .. input.Steering.X > 0.3f ? ["move-right"] : input.Steering.X < -0.3f ? ["move-left"] : Array.Empty<string>(),
                .. input.Steering.Y > 0.3f ? ["move-up"] : input.Steering.Y < -0.3f ? ["move-down"] : Array.Empty<string>(),
                .. input.IsSwingPressed ? ["swing"] : Array.Empty<string>(),
                .. input.IsRollPressed ? ["roll"] : Array.Empty<string>(),
            ];
            game.Play(held.Length == 0 ? "wait 1 step" : $"hold {string.Join(" and ", held)} for 1 step");
        }

        Assert.False(game.Game.Run.Enemies.IsAnyoneAfterHero);
    }

    /// <summary>Walks to a free tile beside another one, and pushes against what is on that one.</summary>
    private void WalkUpTo(GameFiles files, (int Column, int Row) tile, Func<bool> isThere)
    {
        (int column, int row) = tile;
        var map = game.Game.Run.Area.Map;

        foreach ((string action, int columns, int rows) in Directions)
        {
            (int Column, int Row) beside = (column - columns, row - rows);

            if (map.GetShape(beside.Column, beside.Row) != Shvlchck.TileMaps.TileShape.Empty)
            {
                continue;
            }

            WayFinder way = new(map, files.Rules.Walk.Box);
            way.LeadTo(GetMiddle(beside));

            if (way.CountTilesLeft(game.Game.Hero.Feet) != WayFinder.NoWay)
            {
                Walk(files, GetMiddle(beside) + (new Vector2(columns, rows) * 0.45f), action, isThere);
                return;
            }
        }

        Assert.Fail($"No free tile beside {tile} can be reached.");
    }

    /// <param name="goal">Where to go, as the middle of her box.</param>
    /// <param name="push">What to hold once she is there, or null to try all directions in turn.</param>
    private void Walk(GameFiles files, Vector2 goal, string? push, Func<bool> isThere)
    {
        WayFinder way = new(game.Game.Run.Area.Map, files.Rules.Walk.Box);
        way.LeadTo(goal);

        for (int step = 0; step < 6000 && !isThere(); step++)
        {
            // Whoever is after her has to be dealt with first, because she cannot dig or open anything before that.
            FightOffFollowers(files);
            game.Game.Hero.Heal(99);
            Vector2 feet = game.Game.Hero.Feet;
            Vector2 next = way.FindNextFeet(feet) ?? throw new InvalidOperationException($"No way leads to {goal}.");
            Vector2 left = next - feet;
            List<string> held = [];

            if (Math.Abs(left.X) > 0.05f)
            {
                held.Add(left.X > 0f ? "move-right" : "move-left");
            }

            if (Math.Abs(left.Y) > 0.05f)
            {
                held.Add(left.Y > 0f ? "move-up" : "move-down");
            }

            if (held.Count == 0)
            {
                held.Add(push ?? Directions[step % Directions.Length].Action);
            }

            game.Play($"hold {string.Join(" and ", held)} for 1 step");
        }

        Assert.True(isThere(), $"She did not get to {goal}, and stands at {game.Game.Hero.Feet}.");
    }

    private (int Column, int Row) FindMark(string mark)
    {
        var area = game.Game.Run.Area;

        for (int column = 0; column < area.Map.Columns; column++)
        {
            for (int row = 0; row < area.Map.Rows; row++)
            {
                if (area.GetMark(column, row) == mark)
                {
                    return (column, row);
                }
            }
        }

        throw new InvalidOperationException($"The area {area.Name} has no tile with the mark '{mark}'.");
    }

    private static Vector2 GetMiddle((int Column, int Row) tile)
    {
        return new Vector2(tile.Column + 0.5f, tile.Row + 0.5f);
    }
}
