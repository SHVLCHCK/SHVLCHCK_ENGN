// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;

namespace Shvlchck.Placeholders;

/// <summary>Makes rooms in 3D from maps that are seen from above. It keeps what all rooms need, so there is one for the whole game.</summary>
public sealed class RoomPainter
{
    /// <summary>Reads how the rooms look, and puts what they need on the graphics card.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake.</exception>
    public RoomPainter(GameData data, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(graphics);
        Graphics = graphics;
        Look = data.Read(RoomsLook.FileName, RoomsLook.Format);
        Pictures = new PictureShelf(data, graphics);
        Pictures.Prepare(Look.Room.ListPictures());
        Cube = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
    }

    /// <summary>Gets how the rooms look.</summary>
    public RoomsLook Look { get; }

    internal GraphicsDevice Graphics { get; }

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
