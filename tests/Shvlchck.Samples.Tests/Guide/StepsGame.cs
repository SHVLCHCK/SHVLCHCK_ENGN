// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Grids;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Somebody who goes over a map tile by tile. The player sees how far they get, and what they see.</summary>
internal sealed class StepsGame : Game
{
    private static readonly Color Grass = new(0.45f, 0.65f, 0.35f);
    private static readonly Color Mud = new(0.45f, 0.35f, 0.25f);
    private static readonly Color Wall = new(0.35f, 0.35f, 0.4f);

    private readonly StepsFile file;
    private readonly StepsMap map;
    private readonly GridWays ways;
    private readonly GridPointer pointer;
    private readonly MapCamera camera;
    private readonly bool[] seen;
    private readonly List<GridPlace> way = [];

    private GridPlace walker;
    private SpriteSheet? white;

    public StepsGame(GameStart start)
    {
        file = start.Data.Read(StepsFile.FileName, StepsFile.Format);
        map = new StepsMap(file.Rows);
        walker = map.Start;
        ways = new GridWays(map.Columns, map.Rows);
        pointer = new GridPointer(file.Pointing, map.Columns, map.Rows, walker);
        camera = new MapCamera(file.Camera, map.Columns, map.Rows, GetMiddle(walker));
        seen = new bool[map.Columns * map.Rows];
        BeginTurn();
    }

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
    }

    protected override void Update(StepTime time, InputState input)
    {
        pointer.Step(
            new GridPointerInput
            {
                StepsRight = (input.IsDown("move-right") ? 1 : 0) - (input.IsDown("move-left") ? 1 : 0),
                StepsUp = (input.IsDown("move-up") ? 1 : 0) - (input.IsDown("move-down") ? 1 : 0),
                MousePlace = input.MousePosition is Vector2 mouse ? camera.FindPlace(mouse, input.ScreenSize) : null,
                IsMouseUsed = input.HasMouseMoved || input.WasPressed("menu-click"),
            },
            time.StepSeconds);
        camera.Step(
            new MapCameraInput
            {
                Steering = new Vector2(
                    input.GetStrength("view-right") - input.GetStrength("view-left"),
                    input.GetStrength("view-up") - input.GetStrength("view-down")),
                Mouse = pointer.IsLedByMouse ? input.MousePosition : null,
                TileToShow = pointer.IsLedByMouse ? null : pointer.Tile,
                ScreenSize = input.ScreenSize,
            },
            time.StepSeconds);

        if (input.WasPressed("go") && pointer.Tile is GridPlace tile && ways.IsReached(tile))
        {
            walker = tile;
            BeginTurn();
        }

        FindWayToPointer();
    }

    /// <summary>Finds everything that can be reached and seen from the new tile.</summary>
    private void BeginTurn()
    {
        ways.Find(new StepsGround(map), walker, file.StepsInTurn);
        Array.Clear(seen);
        GridSight.MarkSeen(new StepsCover(map), new GridArea(walker, 1), file.Sight, map.Columns, seen);
    }

    private void FindWayToPointer()
    {
        way.Clear();

        if (pointer.Tile is GridPlace tile && ways.IsReached(tile))
        {
            ways.CopyWay(tile, way);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera.GetCamera(frame.Blend, frame.ScreenSize));
        frame.Clear(Color.Black);

        foreach (GridPlace tile in map.ListTiles())
        {
            Color color = map[tile] == '#' ? Wall : map[tile] == 'm' ? Mud : Grass;
            bool isSeen = seen[(tile.Row * map.Columns) + tile.Column];
            DrawTile(frame, tile, size: 0.96f, isSeen ? color : Color.Blend(color, Color.Black, 0.5f), layer: 0);
        }

        foreach (GridPlace tile in ways.Reached)
        {
            DrawTile(frame, tile, size: 0.3f, new Color(0.9f, 0.9f, 0.6f), layer: 1);
        }

        foreach (GridPlace tile in way)
        {
            DrawTile(frame, tile, size: 0.5f, Color.White, layer: 2);
        }

        DrawTile(frame, walker, size: 0.7f, new Color(0.85f, 0.3f, 0.2f), layer: 3);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("walker", walker.ToString());
        state.Add("pointer", pointer.Tile?.ToString() ?? "nothing");
        state.Add("reached", ways.Reached.Length);
        state.Add("seen", seen.Count(isSeen => isSeen));
        state.Add("stepsToPointer", pointer.Tile is GridPlace tile && ways.IsReached(tile) ? ways.GetSteps(tile) : -1);
        state.Add("view", camera.Center);
    }

    private static Vector2 GetMiddle(GridPlace tile)
    {
        return new Vector2(tile.Column + 0.5f, tile.Row + 0.5f);
    }

    private void DrawTile(Frame frame, GridPlace tile, float size, Color color, int layer)
    {
        frame.Draw(new Sprite(white!)
        {
            Position = new Vector3(GetMiddle(tile), 0f),
            Size = new Vector2(size),
            Tint = color,
            Layer = layer,
        });
    }
}
