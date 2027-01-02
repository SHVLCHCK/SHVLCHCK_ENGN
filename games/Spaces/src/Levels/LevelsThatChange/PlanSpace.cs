// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.LevelPlans;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Levels.LevelsThatChange;

/// <summary>The engine puts rooms together by rules, in another way each time. The player walks from room to room and sees the plan above.</summary>
internal sealed class PlanSpace : ISpace
{
    private const int MostPlans = 1_000_000;

    private readonly SpaceTools tools;
    private readonly PlanFile file;
    private readonly Dictionary<string, TileMap> rooms;
    private readonly LevelPlanMaker maker;
    private readonly Sound enterSound;
    private readonly HashSet<int> visited = [];
    private LevelPlanMap planMap;

    public PlanSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(PlanFile.FileName, PlanFile.Format);
        rooms = file.Rooms.ToDictionary(room => room.Key, room => LoadRoom(tools.Data, room.Key, room.Value));
        LevelPlanRoom[] planRooms =
        [
            .. file.Rooms.Select(room => new LevelPlanRoom(room.Key, room.Value.Kind, Levels: null, rooms[room.Key].FindMarks(PlanFile.Way).Count())),
        ];
        LevelPlanRulesCheck.ThrowIfWrong(tools.Data, PlanFile.FileName, "plan", file.Plan, planRooms);

        if (file.Plan.Kinds.Keys.FirstOrDefault(kind => !file.Colors.ContainsKey(kind)) is string kind)
        {
            throw DataMistake.In(PlanFile.FileName, $"'colors' needs a color for the kind '{kind}'.");
        }

        maker = new LevelPlanMaker(file.Plan, planRooms);
        enterSound = Sound.Load(tools.Data, file.EnterSound);
        Plan = maker.Make(tools.Random.NextInteger(0, MostPlans));
        planMap = new LevelPlanMap(Plan);
        (Map, Player) = Enter(Plan.Places[0]);
    }

    public LevelPlan Plan { get; private set; }

    /// <summary>The place of the plan where the player is.</summary>
    public LevelPlanPlace Place { get; private set; } = null!;

    public TileMap Map { get; private set; }

    public Walker Player { get; private set; }

    /// <summary>The open ways, from left to right.</summary>
    public IReadOnlyList<TileMark> Ways { get; private set; } = [];

    public string TopText => file.TopText.Fill(("number", Plan.Number), ("room", Place.Room), ("count", visited.Count));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
        int way = FindWay();

        if (input.WasPressed("use") || (way >= 0 && Place.LeadsTo.Count == 0))
        {
            // The way out of the last room leads into a new plan.
            Begin();
        }
        else if (way >= 0)
        {
            (Map, Player) = Enter(Plan.Places[Place.LeadsTo[way]]);
            tools.Mixer.PlayEffect(enterSound);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(Camera.CreateForMap(Map.Columns, Map.Rows + file.PlanTilesHigh, tilesAround: 2f));
        blocks.DrawMap(frame, Map);

        foreach (TileMark way in Ways)
        {
            blocks.DrawThing(frame, way, blocks.Look.Door);
        }

        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        blocks.DrawBlock(frame, feet, size, blocks.Look.Player, Player.Facing.GetDirection());
        DrawPlan(frame);
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("plan", Plan.Number);
        state.Add("place", Place.Number);
        state.Add("room", Place.Room);
        state.Add("isMirrored", Place.IsMirrored);
    }

    private void Begin()
    {
        Plan = maker.Make(tools.Random.NextInteger(0, MostPlans));
        planMap = new LevelPlanMap(Plan);
        visited.Clear();
        (Map, Player) = Enter(Plan.Places[0]);
        tools.Mixer.PlayEffect(enterSound);
    }

    /// <summary>Opens as many ways of the room as the plan says, and puts the player at its beginning.</summary>
    private (TileMap Map, Walker Player) Enter(LevelPlanPlace place)
    {
        Place = place;
        _ = visited.Add(place.Number);
        TileMap map = place.IsMirrored ? rooms[place.Room].Mirror() : rooms[place.Room].Copy();
        map.IsSolidAboveAndBelow = true;
        Ways = [.. map.FindMarks(PlanFile.Way).OrderBy(mark => mark.Column).Take(Math.Max(1, place.LeadsTo.Count))];

        foreach (TileMark way in Ways)
        {
            map.SetShape(way.Column, way.Row, TileShape.Empty);
        }

        return (map, new Walker(map, file.Player, map.FindTile("player", PlanFile.FileName).BottomCenter, tools.StepsPerSecond));
    }

    /// <summary>Gives the number of the way on which the player stands, or -1.</summary>
    private int FindWay()
    {
        Vector2 middle = Player.Feet + new Vector2(0f, file.Player.Box.TilesHigh / 2f);
        (int column, int row) = ((int)MathF.Floor(middle.X), (int)MathF.Floor(middle.Y));

        for (int way = 0; way < Ways.Count; way++)
        {
            if (Ways[way].Column == column && Ways[way].Row == row)
            {
                return way;
            }
        }

        return -1;
    }


    /// <summary>Every room of the plan is a small block. Visited ones are brighter, and a frame is around the one with the player.</summary>
    private void DrawPlan(Frame frame)
    {
        foreach (LevelPlanPlace place in Plan.Places)
        {
            foreach (int next in place.LeadsTo)
            {
                bool wasTaken = visited.Contains(place.Number) && visited.Contains(next);
                Color line = wasTaken ? tools.Blocks.Look.Mark : tools.Blocks.Look.Wall;
                tools.Blocks.DrawGridLine(frame, FindOnPlan(place), FindOnPlan(Plan.Places[next]), line);
            }
        }

        foreach (LevelPlanPlace place in Plan.Places)
        {
            Vector2 size = new(0.8f);
            Vector2 middle = FindOnPlan(place);
            Color color = file.Colors[place.Kind];
            Color shown = visited.Contains(place.Number) ? color : color with { Alpha = 0.45f };
            tools.Blocks.DrawBlock(frame, middle - new Vector2(0f, size.Y / 2f), size, shown, Vector2.Zero);

            if (place == Place)
            {
                tools.Blocks.DrawFrame(frame, middle - (size / 2f), size, tools.Blocks.Look.Mark);
            }
        }
    }

    private Vector2 FindOnPlan(LevelPlanPlace place)
    {
        Vector2 share = planMap.Find(place);
        return new Vector2(share.X * Map.Columns, Map.Rows + 0.5f + ((1f - share.Y) * (file.PlanTilesHigh - 0.5f)));
    }

    private TileMap LoadRoom(GameData data, string name, PlanRoom room)
    {
        TileMap map = TileMap.Load(data, PlanFile.FileName, new TileMapEntry { Legend = file.Legend, Rows = room.Rows }, $"rooms.{name}");
        return map.FindMarks("player").Any() && map.FindMarks(PlanFile.Way).Any()
            ? map
            : throw DataMistake.In(PlanFile.FileName, $"The room '{name}' needs a tile with the mark 'player', and one with 'way'.");
    }
}
