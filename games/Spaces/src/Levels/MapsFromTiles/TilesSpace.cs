// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Levels.MapsFromTiles;

/// <summary>A map that is drawn as text. Its ground and its walls know their neighbors, and the player builds and removes walls.</summary>
internal sealed class TilesSpace : ISpace, IGroundTiles
{
    private readonly SpaceTools tools;
    private readonly TilesFile file;
    private readonly GroundLayout layout;
    private readonly Dictionary<(int Column, int Row), string> grounds;
    private readonly LevelCamera camera;
    private readonly Sound buildSound;

    public TilesSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(TilesFile.FileName, TilesFile.Format);
        Map = TileMap.LoadFromAbove(tools.Data, TilesFile.FileName, file.Map);
        grounds = Map.Marks.Where(mark => file.Grounds.ContainsKey(mark.Name)).ToDictionary(mark => (mark.Column, mark.Row), mark => mark.Name);
        layout = new GroundLayout(this);
        Player = new Walker(Map, file.Player, Map.FindTile("player", TilesFile.FileName).BottomCenter, tools.StepsPerSecond);
        camera = file.View.CreateCamera(Map.Size, Player.Feet, tools.StepsPerSecond);
        buildSound = Sound.Load(tools.Data, file.BuildSound);
    }

    public TileMap Map { get; }

    public Walker Player { get; }

    public int Columns => Map.Columns;

    public int Rows => Map.Rows;

    public string TopText => file.TopText;

    public string HelpText => file.HelpText;

    /// <summary>The next tile in front of the player that they do not touch, so that no wall is ever built on them.</summary>
    public (int Column, int Row) Goal
    {
        get
        {
            Vector2 half = new Vector2(file.Player.Box.TilesWide, file.Player.Box.TilesHigh) / 2f;
            Vector2 middle = Player.Feet + new Vector2(0f, half.Y);
            Vector2 place = middle + (Player.Facing.GetDirection() * (half + Vector2.One));
            return ((int)MathF.Floor(place.X), (int)MathF.Floor(place.Y));
        }
    }

    /// <summary>The player can build on the ground, but not on water and not at the edge of the map.</summary>
    public bool CanBuild => IsInside(Goal.Column, Goal.Row) && (GetGround(Goal.Column, Goal.Row) is null || Map.GetShape(Goal.Column, Goal.Row) == TileShape.Empty);

    public string? GetGround(int column, int row)
    {
        return grounds.GetValueOrDefault((column, row));
    }

    /// <summary>Water is solid too, because nobody can walk there. It is a ground and no wall.</summary>
    public bool IsWall(int column, int row)
    {
        return !Map.Contains(column, row) || (Map.GetShape(column, row) == TileShape.Solid && GetGround(column, row) is null);
    }

    public void Step(InputState input)
    {
        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
        camera.Follow(Player.Feet, input.ScreenSize);

        if (input.WasPressed("use") && CanBuild)
        {
            // The map is the only thing that changes. Walking and drawing ask it again in every step.
            (int column, int row) = Goal;
            bool isWall = Map.GetShape(column, row) == TileShape.Solid;
            _ = grounds.Remove((column, row));
            Map.SetShape(column, row, isWall ? TileShape.Empty : TileShape.Solid);
            tools.Mixer.PlayEffect(buildSound);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        blocks.DrawMap(frame, Map);

        for (int column = 0; column < Columns; column++)
        {
            for (int row = 0; row < Rows; row++)
            {
                DrawTile(frame, column, row);
            }
        }

        if (CanBuild)
        {
            blocks.DrawFrame(frame, new Vector2(Goal.Column, Goal.Row), Vector2.One, blocks.Look.Mark);
        }

        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        blocks.DrawBlock(frame, feet, size, blocks.Look.Player, Player.Facing.GetDirection());
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("goal", $"{Goal.Column}, {Goal.Row}");
        state.Add("canBuild", CanBuild);
    }

    private bool IsInside(int column, int row)
    {
        return column > 0 && column < Columns - 1 && row > 0 && row < Rows - 1;
    }

    /// <summary>The engine says for each quarter of a tile how it meets its neighbors. Here that decides where the ground ends.</summary>
    private void DrawTile(Frame frame, int column, int row)
    {
        string? ground = GetGround(column, row);

        if (ground is null && !IsWall(column, row))
        {
            return;
        }

        foreach (TileQuarter quarter in TileQuarter.All)
        {
            if (ground is not null)
            {
                DrawGround(frame, new Vector2(column, row), quarter, layout.FindCaseOfGround(ground, column, row, quarter), file.Grounds[ground]);
            }
            else
            {
                DrawEdge(frame, new Vector2(column, row), quarter, layout.FindCaseOfWall(column, row, quarter));
            }
        }
    }

    private void DrawGround(Frame frame, Vector2 tile, TileQuarter quarter, QuarterCase how, Color color)
    {
        bool endsAtSide = how is QuarterCase.UprightEdge or QuarterCase.OuterCorner;
        bool endsAbove = how is QuarterCase.LevelEdge or QuarterCase.OuterCorner;
        DrawPart(endsAtSide ? file.EdgeTiles : 0f, endsAbove ? file.EdgeTiles : 0f);

        void DrawPart(float side, float end)
        {
            Vector2 corner = tile + new Vector2(quarter.IsRight ? 0.5f : side, quarter.IsUpper ? 0.5f : end);
            tools.Blocks.DrawGround(frame, corner, new Vector2(0.5f - side, 0.5f - end), color);
        }
    }

    /// <summary>A line goes around every group of walls, and never between two of them.</summary>
    private void DrawEdge(Frame frame, Vector2 tile, TileQuarter quarter, QuarterCase how)
    {
        Vector2 middle = tile + new Vector2(0.5f);
        Vector2 corner = middle + (new Vector2(quarter.Side, quarter.End) / 2f);

        if (how is QuarterCase.UprightEdge or QuarterCase.OuterCorner)
        {
            tools.Blocks.DrawLine(frame, new Vector2(corner.X, middle.Y), corner, tools.Blocks.Look.Ledge, 0.5f);
        }

        if (how is QuarterCase.LevelEdge or QuarterCase.OuterCorner)
        {
            tools.Blocks.DrawLine(frame, new Vector2(middle.X, corner.Y), corner, tools.Blocks.Look.Ledge, 0.5f);
        }
    }
}
