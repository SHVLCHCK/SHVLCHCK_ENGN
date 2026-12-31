// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>The ground of the village: ways with uneven edges, and grass between them that moves in the wind.</summary>
internal sealed class VillageMeadow
{
    private const string PathMark = "path";

    /// <summary>In tiles: the ground around the map is a little lower, so that the two do not flicker where they meet.</summary>
    private const float Lower = 0.02f;

    /// <summary>In tiles: how far away grass still has all its blades. The camera is never nearer than half of it.</summary>
    private const float FullDistance = 45f;
    private const float Reach = 140f;

    /// <summary>Grass stops growing where a tile is this much way or wall, from 0 to 1.</summary>
    private const float MostWay = 0.45f;

    private readonly MeshInstance[] ground;
    private readonly GrassField field;
    private readonly GrassLook look;
    private readonly EffectWind wind;
    private readonly float sway;

    /// <param name="look">How the ground looks.</param>
    /// <param name="map">The village.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    public VillageMeadow(VillageGround look, TileMap map, PictureShelf shelf, GameData data, GraphicsDevice graphics)
    {
        Vector2 size = new(map.Columns, map.Rows);
        MeshData around = CreateFlat(new Vector2(-look.Beyond), size + new Vector2(look.Beyond * 2f), -Lower, look.TilesPerPicture);
        ground =
        [
            new MeshInstance(graphics.CreateMesh(around), shelf.Get(look.Picture)),
            .. RoomShapes.Build(CreateLevelMap(map), CreateRoomLook(look)).Select(
                surface => new MeshInstance(graphics.CreateMesh(surface.Shape), shelf.Get(surface.Picture))),
        ];

        this.look = EffectGrass.Read(data, look.Grass).Look;
        this.look.RootColor = look.GrassRoot;
        this.look.TipColor = look.GrassTip;
        this.look.Height = look.GrassHeight;
        this.look.Width = look.GrassWidth;
        this.look.FullDistance = FullDistance;
        this.look.Reach = Reach;
        wind = EffectWind.Read(data, look.Wind);
        sway = look.Sway;

        MeshData meadow = CreateFlat(new Vector2(-look.GrassBeyond), size + new Vector2(look.GrassBeyond * 2f), 0f, 1f);
        field = graphics.CreateGrassField(meadow, new GrassPlan { BladesPerUnit = look.BladesPerTile, FindAmount = place => FindGrass(map, RoomShapes.ToMap(place)) });
    }

    /// <summary>The wind, which also takes smoke along.</summary>
    public Wind Wind => wind.Wind;

    public void Step(float seconds)
    {
        wind.Step(seconds);
    }

    /// <summary>Finds how the wind turns something that sways, such as a tree.</summary>
    /// <param name="place">Where it stands in the world.</param>
    public Quaternion FindSway(Vector3 place)
    {
        Vector3 velocity = wind.Wind.FindVelocity(place);
        float speed = velocity.Length();
        return speed < 0.001f
            ? Quaternion.Identity
            : Quaternion.CreateFromAxisAngle(Vector3.Cross(Vector3.UnitY, velocity / speed), float.DegreesToRadians(speed * sway));
    }

    /// <summary>Draws the ground and the grass.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="feet">Where people stand, who push the grass aside.</param>
    public void Draw(Frame frame, ReadOnlySpan<GrassPush> feet)
    {
        foreach (MeshInstance surface in ground)
        {
            frame.Draw(surface);
        }

        frame.Draw(new Grass(field, look) { Wind = wind.Wind }, feet);
    }

    /// <summary>Everything is level ground here. Houses are models of their own.</summary>
    private static TileMap CreateLevelMap(TileMap map)
    {
        TileMap level = map.Copy();

        for (int row = 0; row < map.Rows; row++)
        {
            for (int column = 0; column < map.Columns; column++)
            {
                level.SetShape(column, row, TileShape.Empty);
            }
        }

        return level;
    }

    private static RoomLook CreateRoomLook(VillageGround look)
    {
        return new RoomLook
        {
            WallHeight = 1f,
            FrontWallHeight = 1f,
            Pictures = new RoomPictures { Ground = look.Picture, Sides = look.Picture, Top = look.Picture },
            TilesPerPicture = look.TilesPerPicture,
            Corners = new RoomCorners { Darkness = 0f, Reach = 1f, DarknessOutside = 0f },
            Edges = new RoomEdges { Width = 0f, DarknessInside = 0f },
            Kinds = new Dictionary<string, RoomKind> { [PathMark] = new() { Patch = look.Path } },
        };
    }

    /// <summary>Says how much grass grows at a place: none on ways and below houses, and less beside them.</summary>
    private static float FindGrass(TileMap map, Vector2 place)
    {
        Vector2 fromMiddles = place - new Vector2(0.5f);
        int column = (int)MathF.Floor(fromMiddles.X);
        int row = (int)MathF.Floor(fromMiddles.Y);
        Vector2 share = fromMiddles - new Vector2(column, row);
        float near = float.Lerp(FindWay(map, column, row), FindWay(map, column + 1, row), share.X);
        float far = float.Lerp(FindWay(map, column, row + 1), FindWay(map, column + 1, row + 1), share.X);
        return Math.Clamp((MostWay - float.Lerp(near, far, share.Y)) / MostWay * 2f, 0f, 1f);
    }

    /// <summary>The solid tiles at the edge of the map only keep her inside, so grass grows on them.</summary>
    private static float FindWay(TileMap map, int column, int row)
    {
        bool isInside = column > 0 && row > 0 && column < map.Columns - 1 && row < map.Rows - 1;

        if (!isInside)
        {
            return 0f;
        }

        return map.GetShape(column, row) == TileShape.Solid || map.Marks.Any(mark => mark.Name == PathMark && mark.Column == column && mark.Row == row) ? 1f : 0f;
    }

    /// <summary>A flat rectangle of ground, whose picture repeats.</summary>
    private static MeshData CreateFlat(Vector2 corner, Vector2 size, float height, float tilesPerPicture)
    {
        SurfaceBuilder builder = new(tilesPerPicture);
        ReadOnlySpan<Vector2> places = [corner, corner + new Vector2(size.X, 0f), corner + size, corner + new Vector2(0f, size.Y)];
        Span<SurfaceCorner> corners = stackalloc SurfaceCorner[places.Length];

        for (int index = 0; index < places.Length; index++)
        {
            corners[index] = SurfaceCorner.OnGround(RoomShapes.ToWorld(places[index], height), 1f);
        }

        builder.AddFlat(corners);
        return builder.Create();
    }
}
