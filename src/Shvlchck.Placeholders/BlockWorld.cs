// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Placeholders;

/// <summary>An open world in 3D that is made from a map, with somebody who walks in it. The rules know only the map.</summary>
public sealed class BlockWorld : IDisposable
{
    /// <summary>How far the ground goes on around the map, so that nobody sees its end.</summary>
    private const float GroundAround = 300f;

    private readonly PlaceholderPainters painters;
    private readonly BlockWorldSettings settings;
    private readonly FollowCamera camera;
    private readonly MeshCopies walls;
    private readonly Dictionary<string, ModelMeshes> models;
    private readonly TileMark[] things;

    /// <param name="painters">What draws the blocks.</param>
    /// <param name="settings">The world.</param>
    /// <param name="map">The map. It is the value <c>map</c> of the file.</param>
    /// <param name="fileName">The file with the world, for messages about mistakes.</param>
    /// <param name="modelsFileName">The file with the models that stand in it.</param>
    public BlockWorld(PlaceholderPainters painters, BlockWorldSettings settings, TileMapEntry map, string fileName, string modelsFileName)
    {
        this.painters = painters;
        this.settings = settings;
        Map = TileMap.LoadFromAbove(painters.Data, fileName, map);
        Player = new Walker(Map, settings.Player, Map.FindTile("player", fileName).BottomCenter, painters.StepsPerSecond);
        camera = new FollowCamera(settings.Camera, GetPlayerPlace(blend: 1f));

        ModelsFile file = ModelsFile.Load(painters.Data, modelsFileName);
        ModelShelf shelf = new(file, painters.Rooms.Pictures, painters.Graphics);
        models = file.Models.Keys.ToDictionary(name => name, shelf.Create);
        things = [.. Map.Marks.Where(mark => models.ContainsKey(mark.Name))];
        walls = painters.Graphics.CreateMeshCopies([.. FindWalls()]);
    }

    /// <summary>Gets the map.</summary>
    public TileMap Map { get; }

    /// <summary>Gets the player, who walks on the map.</summary>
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
    /// <param name="way">Where the player wants to go, such as from <see cref="InputState.GetDirection"/>. Y points up on the map.</param>
    /// <param name="isSlow">Whether the player walks slowly.</param>
    public void Step(Vector2 way, bool isSlow = false)
    {
        Player.Step(way, isSlow);
        camera.Follow(GetPlayerPlace(blend: 1f), 1f / painters.StepsPerSecond);
    }

    /// <summary>Draws the world and the player. The game gives the picture its light and its sky.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    /// <param name="marks">Whether the ground shows footprints.</param>
    public void Draw(Frame frame, float blend, GroundMarks marks = GroundMarks.None)
    {
        WorldPainter worlds = painters.Worlds;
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

        BlocksLook look = painters.Blocks.Look;
        Vector3 block = new(settings.Player.Box.TilesWide, settings.TilesHigh, settings.Player.Box.TilesHigh);
        worlds.DrawSomebody(
            frame, GetPlayerPlace(blend), block, look.Player, look.Mark, RoomShapes.ToWorld(Player.Facing.GetDirection()));
    }

    /// <summary>Frees the shapes on the graphics card.</summary>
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
