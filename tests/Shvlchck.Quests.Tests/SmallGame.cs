// 261230_code
// 261230_documentation
using System.Numerics;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.SavedGames;
using Shvlchck.TileMaps;

namespace Shvlchck.Quests.Tests;

/// <summary>
/// A small game made by chance: rooms behind doors, with chests that hold keys, and one with a crown. Each room is an area of its own,
/// and each of its doors has a way out behind it.
/// </summary>
internal sealed class SmallGame
{
    private readonly List<List<int>> children = [];
    private readonly List<string?> doorThings = [];
    private readonly List<(int Room, string Thing)> chests = [];

    private SmallGame()
    {
    }

    public static string QuestsContents => """
        {
          "formatVersion": 1,
          "quests": [
            {
              "id": "the-crown",
              "name": "The crown",
              "steps": [ { "doneWith": ["found-crown"], "says": "Find the crown." } ],
              "finished": "It is found."
            }
          ]
        }
        """;

    public static SmallGame Create(Random random)
    {
        SmallGame game = new();
        int rooms = random.Next(2, 5);
        game.children.Add([]);
        game.doorThings.Add(null);

        for (int room = 1; room < rooms; room++)
        {
            game.children[random.Next(room)].Add(room);
            game.children.Add([]);
            game.doorThings.Add(random.Next(5) switch { 0 => null, 1 => "large-key", _ => "small-key" });
        }

        int keys = random.Next(0, 5);

        for (int chest = 0; chest < keys; chest++)
        {
            game.chests.Add((random.Next(rooms), random.Next(4) == 0 ? "large-key" : "small-key"));
        }

        game.chests.Add((random.Next(rooms), "crown"));
        return game;
    }

    /// <summary>The names of the doors and chests, which are all of them.</summary>
    public IEnumerable<string> Openables =>
        Enumerable.Range(0, children.Count).Where(room => doorThings[room] is not null).Select(room => $"door-{room}")
            .Concat(chests.Select((_, index) => $"chest-{index}"));

    public string WriteFinds()
    {
        HashSet<string> things = [.. chests.Select(chest => chest.Thing), .. doorThings.OfType<string>()];
        Dictionary<string, object> file = new()
        {
            ["formatVersion"] = 1,
            ["things"] = things.ToDictionary(
                thing => thing,
                thing => new { name = thing, about = thing, canBeSeveral = thing == "small-key" }),
            ["chests"] = chests.Select((chest, index) => (chest, index)).ToDictionary(
                entry => $"chest-{entry.index}",
                entry => new { holds = new Dictionary<string, int> { [entry.chest.Thing] = 1 } }),
            ["doors"] = Enumerable.Range(0, children.Count).Where(room => doorThings[room] is not null).ToDictionary(
                room => $"door-{room}",
                room => new { needsThing = doorThings[room], usesItUp = doorThings[room] == "small-key" }),
        };
        return JsonSerializer.Serialize(file);
    }

    /// <summary>Makes new maps of all rooms, as areas with ways out.</summary>
    public List<WalkArea> CreateAreas()
    {
        return [.. Enumerable.Range(0, children.Count).Select(CreateArea)];
    }

    private WalkArea CreateArea(int room)
    {
        int[] inside = [.. chests.Select((chest, index) => (chest, index)).Where(entry => entry.chest.Room == room).Select(entry => entry.index)];
        int width = 4 + (2 * Math.Max(children[room].Count, inside.Length));
        TileShape[,] shapes = new TileShape[width, 5];
        List<TileMark> marks = [new TileMark("arrival", 1, 1)];
        Dictionary<string, MarkInArea> exits = [];

        for (int column = 0; column < width; column++)
        {
            for (int row = 0; row < 5; row++)
            {
                shapes[column, row] = column == 0 || column == width - 1 || row != 1 ? TileShape.Solid : TileShape.Empty;
            }
        }

        // The chests are in niches below the corridor, and the doors are above it, each with its way out behind.
        for (int index = 0; index < inside.Length; index++)
        {
            int column = 2 + (2 * index);
            shapes[column, 0] = TileShape.Empty;
            marks.Add(new TileMark($"chest-{inside[index]}", column, 0));
        }

        for (int index = 0; index < children[room].Count; index++)
        {
            int child = children[room][index];
            int column = 2 + (2 * index);
            shapes[column, 2] = TileShape.Empty;
            shapes[column, 3] = TileShape.Empty;
            marks.Add(new TileMark($"way-{child}", column, 3));
            exits[$"way-{child}"] = new MarkInArea($"room-{child}", "arrival");

            if (doorThings[child] is not null)
            {
                marks.Add(new TileMark($"door-{child}", column, 2));
            }
        }

        return new WalkArea($"room-{room}", new TileMap(shapes, marks) { IsSolidAboveAndBelow = true }) { Exits = exits };
    }

    /// <summary>A player in this game, with the classes that a game uses.</summary>
    public sealed class Player
    {
        private readonly List<WalkArea> areas;
        private readonly Dictionary<string, ChestsAndDoors> rooms;

        public Player(FindsRules finds, QuestRules quests, SmallGame game, GameMemory memory)
        {
            areas = game.CreateAreas();
            Memory = memory;
            Carried = new CarriedThings(finds, memory);
            rooms = areas.ToDictionary(area => area.FileName, area => new ChestsAndDoors(Carried, area.Map));
            Quests = new QuestLog(quests, memory);
        }

        public GameMemory Memory { get; }

        public CarriedThings Carried { get; }

        public QuestLog Quests { get; }

        public bool HasFinished => Quests.Quests.All(quest => quest.Status == QuestStatus.Finished);

        /// <summary>The closed chests and doors that the player stands beside and has what it takes to open.</summary>
        public List<(string Area, string Name)> FindOpenable()
        {
            HashSet<(string Area, int Column, int Row)> reached = Walk();
            return
            [
                .. rooms.SelectMany(room => room.Value.All.Select(one => (Area: room.Key, One: one)))
                    .Where(entry => !rooms[entry.Area].IsOpen(entry.One.Name)
                        && entry.One.Tiles.Any(tile => IsBeside(reached, entry.Area, tile))
                        && (entry.One.Lock.NeedsThing is not string thing || Carried.Has(thing)))
                    .Select(entry => (entry.Area, entry.One.Name)),
            ];
        }

        public void Open(string area, string name)
        {
            Assert.Equal(OpeningOutcome.Opened, rooms[area].Open(name).Outcome);
            Quests.Step();
        }

        public bool IsOpen(string area, string name)
        {
            return rooms[area].IsOpen(name);
        }

        public IEnumerable<(string Area, string Name)> ListAll()
        {
            return rooms.SelectMany(room => room.Value.All.Select(one => (room.Key, one.Name)));
        }

        private static bool IsBeside(HashSet<(string Area, int Column, int Row)> reached, string area, TileMark tile)
        {
            return reached.Contains((area, tile.Column + 1, tile.Row)) || reached.Contains((area, tile.Column - 1, tile.Row))
                || reached.Contains((area, tile.Column, tile.Row + 1)) || reached.Contains((area, tile.Column, tile.Row - 1));
        }

        private HashSet<(string Area, int Column, int Row)> Walk()
        {
            HashSet<(string Area, int Column, int Row)> reached = [("room-0", 1, 1)];
            Stack<(string Area, int Column, int Row)> next = new(reached);

            while (next.TryPop(out (string Area, int Column, int Row) here))
            {
                WalkArea area = areas.Single(one => one.FileName == here.Area);
                TileMark? way = area.Map.Marks.FirstOrDefault(
                    mark => mark.Column == here.Column && mark.Row == here.Row && area.Exits.ContainsKey(mark.Name));
                List<(string Area, int Column, int Row)> around =
                [
                    (here.Area, here.Column + 1, here.Row),
                    (here.Area, here.Column - 1, here.Row),
                    (here.Area, here.Column, here.Row + 1),
                    (here.Area, here.Column, here.Row - 1),
                ];

                if (way is not null)
                {
                    around.Add((area.Exits[way.Name].Area, 1, 1));
                }

                foreach ((string name, int column, int row) in around)
                {
                    if (areas.Single(one => one.FileName == name).Map.GetShape(column, row) != TileShape.Solid
                        && reached.Add((name, column, row)))
                    {
                        next.Push((name, column, row));
                    }
                }
            }

            return reached;
        }
    }
}
