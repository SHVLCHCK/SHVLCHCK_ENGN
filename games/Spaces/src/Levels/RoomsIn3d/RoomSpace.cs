// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Levels.RoomsIn3d;

/// <summary>A room in 3D that is made from the same text as a map. The player can look at both, and the rules know only the map.</summary>
internal sealed class RoomSpace : ISpace, IDisposable
{
    private readonly SpaceTools tools;
    private readonly RoomFile file;
    private readonly TileMap map;
    private readonly LevelCamera mapCamera;
    private readonly ShownRoom room;
    private readonly Dictionary<string, ModelMeshes> models;
    private readonly TileMark[] things;

    public RoomSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(RoomFile.FileName, RoomFile.Format);
        map = TileMap.LoadFromAbove(tools.Data, RoomFile.FileName, file.Map);
        Player = new Walker(map, file.Player, map.FindTile("player", RoomFile.FileName).BottomCenter, tools.StepsPerSecond);
        mapCamera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
        room = tools.Rooms.CreateRoom(map, Player.Feet);

        ModelsFile modelsFile = ModelsFile.Load(tools.Data, RoomFile.ModelsFileName);
        ModelShelf shelf = new(modelsFile, tools.Rooms.Pictures, tools.Graphics);
        models = modelsFile.Models.Keys.ToDictionary(name => name, shelf.Create);
        things = [.. map.Marks.Where(mark => models.ContainsKey(mark.Name))];

        // Nobody walks through a table. This comes after the room is made, because every solid tile in it becomes a wall.
        foreach (TileMark thing in things)
        {
            map.SetShape(thing.Column, thing.Row, TileShape.Solid);
        }
    }

    public Walker Player { get; }

    /// <summary>Whether the picture shows the map from above instead of the room.</summary>
    public bool IsFlat { get; private set; }

    public string TopText => IsFlat ? file.MapText : file.RoomText;

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        IsFlat ^= input.WasPressed("use");
        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
        room.Follow(Player.Feet, 1f / tools.StepsPerSecond);
        mapCamera.Follow(Player.Feet, input.ScreenSize);
    }

    public void Draw(Frame frame, float blend)
    {
        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);

        if (IsFlat)
        {
            DrawMap(frame, feet, blend);
        }
        else
        {
            DrawRoom(frame, feet, blend);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("isFlat", IsFlat);
    }

    public void Dispose()
    {
        room.Dispose();

        foreach (ModelMeshes model in models.Values)
        {
            model.Dispose();
        }
    }

    private void DrawRoom(Frame frame, Vector2 feet, float blend)
    {
        BlocksLook look = tools.Blocks.Look;
        frame.Clear(look.Outside);
        room.Begin(frame, feet, blend);

        foreach (TileMark thing in things)
        {
            models[thing.Name].Draw(frame, RoomShapes.ToWorld(thing.Center), Quaternion.Identity);

            if (file.Lamps.TryGetValue(thing.Name, out float tiles))
            {
                frame.Draw(new Lamp(tiles)
                {
                    Position = RoomShapes.ToWorld(thing.Center, file.LampTilesUp),
                    Color = tools.Rooms.Look.Lamp,
                    Strength = tools.Rooms.Look.LampStrength,
                });
            }
        }

        // The box of the rules lies on the ground, and the block stands on its middle.
        Vector2 middle = feet + new Vector2(0f, file.Player.Box.TilesHigh / 2f);
        Vector3 size = new(file.Player.Box.TilesWide, file.TilesHigh, file.Player.Box.TilesHigh);
        room.DrawSomebody(frame, middle, size, look.Player, look.Mark, Player.Facing.GetDirection());
    }

    private void DrawMap(Frame frame, Vector2 feet, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(mapCamera.GetCamera(blend, frame.ScreenSize));
        blocks.DrawMap(frame, map);

        foreach (TileMark thing in things)
        {
            blocks.DrawThing(frame, thing, blocks.Look.Thing, 0.6f);
        }

        blocks.DrawBlock(
            frame, feet, new Vector2(file.Player.Box.TilesWide, file.Player.Box.TilesHigh), blocks.Look.Player, Player.Facing.GetDirection());
    }
}
