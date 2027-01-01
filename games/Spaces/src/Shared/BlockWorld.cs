// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>An open world in 3D that is made from a map, with somebody who walks in it. The rules know only the map.</summary>
internal sealed class BlockWorld : IDisposable
{
    /// <summary>How far the ground goes on around the map, so that nobody sees its end.</summary>
    private const float GroundAround = 300f;

    private readonly SpaceTools tools;
    private readonly BlockWorldSettings settings;
    private readonly FollowCamera camera;
    private readonly MeshCopies walls;
    private readonly Dictionary<string, ModelMeshes> models;
    private readonly TileMark[] things;

    /// <param name="tools">What the game gives to a space.</param>
    /// <param name="settings">The world.</param>
    /// <param name="map">The map. It is the value <c>map</c> of the file.</param>
    /// <param name="fileName">The file with the world, for messages about mistakes.</param>
    /// <param name="modelsFileName">The file with the models that stand in it.</param>
    public BlockWorld(SpaceTools tools, BlockWorldSettings settings, TileMapEntry map, string fileName, string modelsFileName)
    {
        this.tools = tools;
        this.settings = settings;
        Map = SpaceMaps.LoadFromAbove(tools.Data, fileName, map);
        Player = new Walker(Map, settings.Player, SpaceMaps.FindFeet(Map, "player", fileName), tools.StepsPerSecond);
        camera = new FollowCamera(settings.Camera, GetPlayerPlace(blend: 1f));

        ModelsFile file = ModelsFile.Load(tools.Data, modelsFileName);
        ModelShelf shelf = new(file, tools.Rooms.Pictures, tools.Graphics);
        models = file.Models.Keys.ToDictionary(name => name, shelf.Create);
        things = [.. Map.Marks.Where(mark => models.ContainsKey(mark.Name))];
        walls = tools.Graphics.CreateMeshCopies([.. FindWalls()]);
    }

    public TileMap Map { get; }

    public Walker Player { get; }

    /// <summary>Gives the middle of the ground below the player.</summary>
    public Vector3 GetPlayerPlace(float blend)
    {
        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        return RoomShapes.ToWorld(feet + new Vector2(0f, settings.Player.Box.TilesHigh / 2f));
    }

    /// <summary>Gives the middle of the ground of each tile with a mark.</summary>
    public IReadOnlyList<Vector3> FindPlaces(string mark)
    {
        return [.. Map.FindMarks(mark).Select(tile => RoomShapes.ToWorld(tile.Center))];
    }

    /// <summary>Lets the player walk, and the camera follow.</summary>
    public void Step(InputState input)
    {
        Player.Step(Steering.Read(input), input.IsDown("walk-slowly"));
        camera.Follow(GetPlayerPlace(blend: 1f), 1f / tools.StepsPerSecond);
    }

    /// <summary>Draws the world and the player. The space gives the picture its light and its sky.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    /// <param name="marks">Whether the ground shows footprints.</param>
    public void Draw(Frame frame, float blend, GroundMarks marks = GroundMarks.None)
    {
        WorldPainter worlds = tools.Worlds;
        frame.UseCamera(camera.GetCamera(blend));

        Vector2 size = new(Map.Columns, Map.Rows);
        frame.Draw(new MeshInstance(worlds.Cube, worlds.White)
        {
            Position = RoomShapes.ToWorld(size / 2f, height: -0.5f),
            Scale = new Vector3(size.X + GroundAround, 1f, size.Y + GroundAround),
            Tint = settings.Ground,
            Marks = marks,
        });
        frame.Draw(new CopiedMesh(worlds.Cube, worlds.White, walls));

        foreach (TileMark thing in things)
        {
            models[thing.Name].Draw(frame, RoomShapes.ToWorld(thing.Center), Quaternion.Identity);
        }

        BlocksLook look = tools.Blocks.Look;
        Vector3 block = new(settings.Player.Box.TilesWide, settings.TilesHigh, settings.Player.Box.TilesHigh);
        worlds.DrawSomebody(
            frame, GetPlayerPlace(blend), block, look.Player, look.Mark, RoomShapes.ToWorld(Player.Facing.GetDirection()));
    }

    public void Dispose()
    {
        walls.Dispose();

        foreach (ModelMeshes model in models.Values)
        {
            model.Dispose();
        }
    }

    /// <summary>A solid tile is a wall, except where a model stands.</summary>
    private IEnumerable<MeshCopy> FindWalls()
    {
        HashSet<(int Column, int Row)> taken = [.. things.Select(thing => (thing.Column, thing.Row))];
        Vector3 size = new(1f, settings.WallHeight, 1f);
        return
            from row in Enumerable.Range(0, Map.Rows)
            from column in Enumerable.Range(0, Map.Columns)
            where Map.GetShape(column, row) == TileShape.Solid && !taken.Contains((column, row))
            select new MeshCopy(RoomShapes.ToWorld(new Vector2(column + 0.5f, row + 0.5f), size.Y / 2f)) { Scale = size, Tint = settings.Wall };
    }
}
