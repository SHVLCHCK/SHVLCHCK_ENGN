// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Games.Spaces.TheComputersTurn.Planning;

/// <summary>A small board game. The computer plans its whole turn, and thinks of what the player would answer.</summary>
internal sealed class PlanningSpace : ISpace
{
    /// <summary>The actions of the player, in the order of <see cref="BlockMove"/>.</summary>
    private static readonly string[] Actions = ["move-left", "move-right", "move-up", "move-down", "end-turn"];

    /// <summary>The rules keep a bit for each tile in one number.</summary>
    private const int MostTiles = 64;

    private readonly SpaceTools tools;
    private readonly PlanningFile file;
    private readonly TileMap map;
    private readonly TurnPlanner<BlockSituation, BlockMove> planner;
    private readonly Camera camera;
    private readonly Sound takeSound;
    private readonly List<int> plannedWay = [];
    private int movesDone;
    private int stepsUntilMove;

    public PlanningSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(PlanningFile.FileName, PlanningFile.Format);
        map = TileMap.Load(tools.Data, PlanningFile.FileName, file.Map);
        map.ThrowIfLargerThan(MostTiles, PlanningFile.FileName);
        Game = new BlockGame(map, file.StepsPerTurn);
        planner = new TurnPlanner<BlockSituation, BlockMove>(Game);
        takeSound = Sound.Load(tools.Data, file.TakeSound);
        camera = Camera.CreateForMap(map.Columns, map.Rows, tilesAround: 1.5f);
        Situation = Begin();
    }

    /// <summary>The rules.</summary>
    public BlockGame Game { get; }

    public BlockSituation Situation { get; private set; }

    /// <summary>How many situations the computer has looked at in its last turn.</summary>
    public int SituationsLookedAt => planner.SituationCount;

    public string TopText
    {
        get
        {
            int ahead = Situation.Points[0] - Situation.Points[1];
            string text = !Situation.IsOver ? (Situation.Side == 0 ? file.Texts.OwnTurn : file.Texts.OtherTurn)
                : ahead == 0 ? file.Texts.Even
                : ahead > 0 ? file.Texts.Won
                : file.Texts.Lost;
            return text.Fill(("own", Situation.Points[0]), ("other", Situation.Points[1]), ("steps", Situation.StepsLeft));
        }
    }

    public string HelpText => (Situation.IsOver ? file.Texts.Again : file.Texts.Help).Fill(("looked", SituationsLookedAt));

    public void Step(InputState input)
    {
        if (Situation.IsOver)
        {
            Situation = input.WasPressed("use") ? Begin() : Situation;
        }
        else if (Situation.Side == 1)
        {
            StepComputer();
        }
        else if (Array.FindIndex(Actions, input.WasPressed) is >= 0 and int wanted && Game.FindGoal(Situation, (BlockMove)wanted) is not null)
        {
            Do((BlockMove)wanted);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(camera);
        blocks.DrawMap(frame, map);
        blocks.DrawGridLines(frame, map.Columns, map.Rows);

        for (int number = 0; number < map.Columns * map.Rows; number++)
        {
            if ((Situation.Blocks & (1UL << number)) != 0)
            {
                blocks.DrawThing(frame, FindTile(number), blocks.Look.Thing, 0.4f);
            }
        }

        // The way that the computer has planned. It stays until the next one.
        for (int part = 1; part < plannedWay.Count; part++)
        {
            blocks.DrawLine(frame, FindTile(plannedWay[part - 1]).Center, FindTile(plannedWay[part]).Center, blocks.Look.Weapon);
        }

        blocks.DrawThing(frame, FindTile(Situation.Places[0]), blocks.Look.Player, 0.7f);
        blocks.DrawThing(frame, FindTile(Situation.Places[1]), blocks.Look.Enemy, 0.7f);
    }

    public void ReportState(GameState state)
    {
        state.Add("turn", Situation.Turn);
        state.Add("points", string.Join(" to ", Situation.Points));
        state.Add("isOver", Situation.IsOver);
    }

    private BlockSituation Begin()
    {
        plannedWay.Clear();
        BlockSituation situation = Game.CreateSituation();
        situation.Places[0] = FindNumbers("player").First();
        situation.Places[1] = FindNumbers("computer").First();
        situation.Blocks = FindNumbers("block").Aggregate(0UL, (all, number) => all | (1UL << number));
        return situation;
    }

    /// <summary>First it thinks a little in each step. Then it shows its moves one after the other.</summary>
    private void StepComputer()
    {
        if (!planner.IsDone)
        {
            _ = planner.Step(file.SituationsPerStep);
            (movesDone, stepsUntilMove) = (0, (int)(file.SecondsPerMove * tools.StepsPerSecond));
            FindWay(planner.IsDone ? planner.ChosenPlan.Moves : []);
        }
        else if (--stepsUntilMove <= 0 && movesDone < planner.ChosenPlan.Moves.Count)
        {
            stepsUntilMove = (int)(file.SecondsPerMove * tools.StepsPerSecond);
            Do(planner.ChosenPlan.Moves[movesDone++]);
        }
    }

    /// <summary>Plays the moves on a copy, to find the way for the line.</summary>
    private void FindWay(IReadOnlyList<BlockMove> moves)
    {
        BlockSituation copy = Game.CreateSituation();
        Game.Copy(Situation, copy);
        plannedWay.Clear();
        plannedWay.Add(copy.Places[1]);

        foreach (BlockMove move in moves)
        {
            _ = Game.TryMove(copy, move);
            plannedWay.Add(copy.Places[1]);
        }
    }

    /// <summary>Both sides move by the same rules.</summary>
    private void Do(BlockMove move)
    {
        (ulong blocks, int side) = (Situation.Blocks, Situation.Side);
        _ = Game.TryMove(Situation, move);

        if (Situation.Blocks != blocks)
        {
            tools.Mixer.PlayEffect(takeSound);
        }

        if (side == 0 && Situation.Side == 1)
        {
            planner.Begin(Situation, file.Computer, tools.Random);
        }
    }

    private TileMark FindTile(int number)
    {
        (int column, int row) = Game.GetTile(number);
        return new TileMark("", column, row);
    }

    private IEnumerable<int> FindNumbers(string mark)
    {
        return map.FindMarks(mark).Select(tile => Game.GetNumber(tile.Column, tile.Row));
    }
}
