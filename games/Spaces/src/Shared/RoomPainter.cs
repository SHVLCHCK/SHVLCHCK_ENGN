// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>Makes rooms in 3D from maps that are seen from above. It keeps what all rooms need, so there is one for the whole game.</summary>
internal sealed class RoomPainter
{
    public RoomPainter(GameData data, GraphicsDevice graphics)
    {
        Graphics = graphics;
        Look = data.Read(RoomsLook.FileName, RoomsLook.Format);
        Pictures = new PictureShelf(data, graphics);
        Pictures.Prepare(Look.Room.ListPictures());
        Cube = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
    }

    public RoomsLook Look { get; }

    public GraphicsDevice Graphics { get; }

    /// <summary>The pictures that are on the graphics card already.</summary>
    public PictureShelf Pictures { get; }

    /// <summary>A box whose sides are one tile long. Every block is this box with another size and color.</summary>
    public Mesh Cube { get; }

    /// <summary>Makes the room of a map. Dispose it when the player leaves it.</summary>
    /// <param name="map">The map.</param>
    /// <param name="feet">Where the player begins.</param>
    public ShownRoom CreateRoom(TileMap map, Vector2 feet)
    {
        return new ShownRoom(this, map, feet);
    }
}

/// <summary>A room in 3D with its light and its camera, and the blocks in it. All places are places on the map.</summary>
internal sealed class ShownRoom : IDisposable
{
    private readonly RoomPainter painter;
    private readonly RoomMeshes meshes;
    private readonly FollowCamera camera;
    private readonly Material dull = new() { Roughness = 1f };
    private readonly Light light;

    public ShownRoom(RoomPainter painter, TileMap map, Vector2 feet)
    {
        this.painter = painter;
        RoomsLook look = painter.Look;
        meshes = new RoomMeshes(RoomShapes.Build(map, look.Room), painter.Pictures, painter.Graphics);
        camera = new FollowCamera(look.Camera, RoomShapes.ToWorld(feet));
        light = new Light
        {
            Direction = new Vector3(0.35f, -1f, -0.45f),
            Color = look.Light,
            AmbientColor = look.Light,
            Strength = look.LightStrength,
            AmbientStrength = look.ShadeStrength,
        };
    }

    /// <summary>Where the upper edge of the picture is in the world, for shadows that lie on the ground.</summary>
    public Vector3 UpOnScreen => camera.UpOnScreen;

    /// <summary>Lets the camera follow the player. Call it in each step.</summary>
    public void Follow(Vector2 feet, float seconds)
    {
        camera.Follow(RoomShapes.ToWorld(feet), seconds);
    }

    /// <summary>Begins a picture: the camera, the light and the room itself.</summary>
    /// <returns>The camera, for whatever else is drawn.</returns>
    public Camera Begin(Frame frame, Vector2 feet, float blend)
    {
        RoomsLook look = painter.Look;
        Camera view = camera.GetCamera(blend);
        frame.UseCamera(view);
        frame.UseLight(light);
        frame.Draw(new Lamp(look.LampTiles)
        {
            Position = RoomShapes.ToWorld(feet, look.LampTilesUp),
            Color = look.Lamp,
            Strength = look.LampStrength,
        });
        meshes.Draw(frame);
        return view;
    }

    /// <summary>Draws a box that stands on the ground.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="middle">The middle of the ground below it.</param>
    /// <param name="size">How wide, high and deep it is, in tiles.</param>
    /// <param name="color">The color.</param>
    /// <param name="direction">Where its right side points on the map. Left out, it is not turned.</param>
    /// <param name="tilesUp">How high it is above the ground.</param>
    /// <param name="glows">Whether it has its full color in the dark too.</param>
    public void DrawBox(
        Frame frame, Vector2 middle, Vector3 size, Color color, Vector2 direction = default, float tilesUp = 0f, bool glows = false)
    {
        frame.Draw(new MeshInstance(painter.Cube, dull)
        {
            Position = RoomShapes.ToWorld(middle, tilesUp + (size.Y / 2f)),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(direction.Y, direction.X)),
            Scale = size,
            Tint = color,
            IsLit = !glows,
        });
    }

    /// <summary>Draws somebody as a box with a mark on the side to which they face.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="middle">The middle of the ground below them.</param>
    /// <param name="size">How wide, high and deep they are, in tiles.</param>
    /// <param name="color">The color.</param>
    /// <param name="mark">The color of the mark.</param>
    /// <param name="direction">Where they face on the map.</param>
    public void DrawSomebody(Frame frame, Vector2 middle, Vector3 size, Color color, Color mark, Vector2 direction)
    {
        const float MarkTiles = 0.12f;
        DrawBox(frame, middle, size, color, direction);
        Vector2 way = direction == Vector2.Zero ? Vector2.UnitX : Vector2.Normalize(direction);
        DrawBox(frame, middle + (way * size.X / 2f), new Vector3(MarkTiles), mark, direction, size.Y * 0.7f);
    }

    /// <summary>Frees the shapes of the room. The pictures stay for the next one.</summary>
    public void Dispose()
    {
        meshes.Dispose();
    }
}
