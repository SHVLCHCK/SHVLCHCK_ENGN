// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Levels.LevelsThatChange;
using Shvlchck.LevelPlans;
using Shvlchck.TileMaps;

namespace Shvlchck.Spaces.Tests.Levels;

/// <summary>Goes through the planned rooms, with the real data.</summary>
public sealed class LevelsThatChangeTests
{
    private const string Name = "levels/levels-that-change";

    [Fact]
    public void TheDoorsLeadThroughThePlanToItsEndAndToANewPlan()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        PlanSpace space = game.Get<PlanSpace>();
        int plan = space.Plan.Number;
        List<string> rooms = [space.Place.Room];

        while (space.Place.LeadsTo.Count > 0)
        {
            int next = space.Place.LeadsTo[0];
            Assert.Equal(space.Place.LeadsTo.Count, space.Ways.Count);
            GoThroughFirstDoor(game, space);
            Assert.Equal(next, space.Place.Number);
            rooms.Add(space.Place.Room);
        }

        Assert.Equal("start-room", rooms[0]);
        Assert.Equal("end-room", rooms[^1]);
        Assert.Equal(6, rooms.Count);
        Assert.Contains("Visited: 6", space.TopText);

        GoThroughFirstDoor(game, space);
        Assert.NotEqual(plan, space.Plan.Number);
        Assert.Equal("start-room", space.Place.Room);
    }

    [Fact]
    public void AnotherPlanCanBeMadeAtAnyTime()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        PlanSpace space = game.Get<PlanSpace>();
        HashSet<string> plans = [];

        for (int time = 0; time < 10; time++)
        {
            game.Play("press use");
            _ = plans.Add(string.Join(", ", space.Plan.Places.Select(place => place.Room)));
        }

        Assert.True(plans.Count > 5, $"Of 10 plans, only {plans.Count} are different.");
    }

    /// <summary>The plan opens only some of the doors, so each of them has to be one that the player can reach.</summary>
    [Fact]
    public void EveryDoorOfEveryRoomCanBeReached()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(SpaceGames.Source, "data"));
        PlanFile file = data.Read(PlanFile.FileName, PlanFile.Format);

        Assert.All(file.Rooms, room =>
        {
            TileMap map = TileMap.Load(data, PlanFile.FileName, new TileMapEntry { Legend = file.Legend, Rows = room.Value.Rows }, $"rooms.{room.Key}");
            TileMark start = map.FindMarks("player").Single();
            Assert.All(map.FindMarks(PlanFile.Way), door => Assert.Contains((start.Column, start.Row), FindWaysTo(map, door).Keys));
        });
    }

    /// <summary>Finds a way around the walls, and walks it.</summary>
    private static void GoThroughFirstDoor(HeadlessGame<SpacesGame> game, PlanSpace space)
    {
        LevelPlanPlace place = space.Place;
        Dictionary<(int Column, int Row), (int Column, int Row)> next = FindWaysTo(space.Map, space.Ways[0]);

        for (int step = 0; step < 2000 && space.Place == place; step++)
        {
            Vector2 feet = space.Player.Feet;
            (int Column, int Row) goal = next[((int)MathF.Floor(feet.X), (int)MathF.Floor(feet.Y + 0.1f))];

            // The box stands on the ground with its lower edge.
            game.Play($"hold {SpaceGames.FindDirection(feet, new Vector2(goal.Column + 0.5f, goal.Row + 0.15f))} for 1 step");
        }

        Assert.NotEqual(place, space.Place);
    }

    /// <summary>Gives the next tile on the way to a door, for each tile from which there is one.</summary>
    private static Dictionary<(int Column, int Row), (int Column, int Row)> FindWaysTo(TileMap map, TileMark door)
    {
        Dictionary<(int Column, int Row), (int Column, int Row)> next = [];
        Queue<(int Column, int Row)> open = new([(door.Column, door.Row)]);

        while (open.TryDequeue(out (int Column, int Row) tile))
        {
            foreach ((int x, int y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                (int Column, int Row) beside = (tile.Column + x, tile.Row + y);

                if (map.Contains(beside.Column, beside.Row) && map.GetShape(beside.Column, beside.Row) == TileShape.Empty && next.TryAdd(beside, tile))
                {
                    open.Enqueue(beside);
                }
            }
        }

        return next;
    }
}
