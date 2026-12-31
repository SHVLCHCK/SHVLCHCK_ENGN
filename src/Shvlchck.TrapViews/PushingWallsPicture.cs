// 261231_code
// 261231_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;
using Shvlchck.Traps;

namespace Shvlchck.TrapViews;

/// <summary>
/// Draws the walls that come out of the sides of a room. Each is a row of slabs, one tile wide, and those that are still behind the wall of the room are
/// not drawn. Arrows on the ground show where a wall comes, and fill up from the wall while it trembles.
/// </summary>
public sealed class PushingWallsPicture
{
    /// <summary>In tiles: how far a wall looks out of the side while it trembles, and how far it trembles.</summary>
    private const float LooksOut = 0.12f;
    private const float Trembling = 0.035f;
    private const float TremblesPerSecond = 13f;

    /// <summary>How much of an arrow is its line, how high above the ground it lies, and how much of it is seen before the wall gets there.</summary>
    private const float LineShare = 0.3f;
    private const float AboveGround = 0.021f;
    private const float FaintArrows = 0.28f;

    private readonly PushingWallLook look;
    private readonly PushingWallSettings settings;
    private readonly RoomMeshes slab;
    private readonly int rows;
    private readonly List<RibbonEdge> arrow = [];

    /// <summary>Makes the slabs.</summary>
    /// <param name="look">How the walls look.</param>
    /// <param name="settings">How they move.</param>
    /// <param name="roomLook">How all rooms look, because the slabs are made in the same way.</param>
    /// <param name="rows">How many rows of ground the room has.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="graphics">The graphics card.</param>
    public PushingWallsPicture(PushingWallLook look, PushingWallSettings settings, RoomLook roomLook, int rows, PictureShelf shelf, GraphicsDevice graphics)
    {
        this.look = look;
        this.settings = settings;
        this.rows = rows;
        slab = new RoomMeshes(CreateSlab(look, roomLook, rows), shelf, graphics);
    }

    /// <summary>Draws the arrows. Call it before everybody who stands on the ground.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="walls">The walls.</param>
    /// <param name="blend">How far the picture is between the last two steps, which is <see cref="Frame.Blend"/>.</param>
    public void DrawGround(Frame frame, PushingWalls walls, float blend)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(walls);
        DrawArrows(frame, walls, walls.Left, blend);
        DrawArrows(frame, walls, walls.Right, blend);
    }

    /// <summary>Draws the walls.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="walls">The walls.</param>
    /// <param name="blend">How far the picture is between the last two steps, which is <see cref="Frame.Blend"/>.</param>
    public void Draw(Frame frame, PushingWalls walls, float blend)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(walls);
        Draw(frame, walls, walls.Left, blend);
        Draw(frame, walls, walls.Right, blend);
    }

    /// <summary>A slab is a wall in a map of its own, with ground around it that is left out.</summary>
    private static IEnumerable<RoomSurface> CreateSlab(PushingWallLook look, RoomLook roomLook, int rows)
    {
        const string Ground = "ground";
        TileShape[,] shapes = new TileShape[3, rows + 2];

        for (int row = 1; row <= rows; row++)
        {
            shapes[1, row] = TileShape.Solid;
        }

        RoomLook slabLook = roomLook with
        {
            WallHeight = look.Height,
            FrontWallHeight = look.Height,
            Pictures = roomLook.Pictures with { Ground = Ground, Sides = look.Sides, Top = look.Top },
        };
        return RoomShapes.Build(new TileMap(shapes), slabLook).Where(surface => surface.Picture != Ground);
    }

    private void Draw(Frame frame, PushingWalls walls, PushingWall wall, float blend)
    {
        if (wall.Phase == PushingWallPhase.Rests)
        {
            return;
        }

        float front = float.Lerp(wall.PreviousFront, wall.Front, blend);

        if (wall.Phase == PushingWallPhase.Warns)
        {
            float share = MathF.Min(wall.Seconds / settings.WarnSeconds, 1f);
            front = (LooksOut * share) + (Trembling * MathF.Sin(wall.Seconds * TremblesPerSecond * MathF.Tau));
        }

        float side = wall.IsLeft ? walls.LeftEdge - wall.Front : walls.RightEdge + wall.Front;

        for (int index = 0; index < front; index++)
        {
            // The slab is in the second column of its map.
            float left = wall.IsLeft ? side + front - index - 1f : side - front + index;

            slab.Draw(frame, new Vector3(left - 1f, 0f, 0f));
        }
    }

    private void DrawArrows(Frame frame, PushingWalls walls, PushingWall wall, float blend)
    {
        if (wall.Phase is not (PushingWallPhase.Warns or PushingWallPhase.Comes))
        {
            return;
        }

        float share = wall.Phase == PushingWallPhase.Warns ? MathF.Min(wall.Seconds / settings.WarnSeconds, 1f) : 1f;
        float front = float.Lerp(wall.PreviousFront, wall.Front, blend);
        float side = wall.IsLeft ? walls.LeftEdge - wall.Front : walls.RightEdge + wall.Front;
        int columns = (int)(settings.Tiles / look.ArrowsApart);
        int lines = (int)(rows / look.ArrowsApart);
        float firstRow = 1f + ((rows - ((lines - 1) * look.ArrowsApart)) / 2f);

        for (int column = 0; column < columns; column++)
        {
            float away = (column + 0.5f) * settings.Tiles / columns;

            if (away - (look.ArrowSize / 2f) < front)
            {
                continue;
            }

            float strength = away <= share * settings.Tiles ? 1f : FaintArrows;

            for (int line = 0; line < lines; line++)
            {
                Vector2 middle = new(wall.IsLeft ? side + away : side - away, firstRow + (line * look.ArrowsApart));
                DrawArrow(frame, middle, wall.IsLeft ? 1f : -1f, look.Arrows with { Alpha = look.Arrows.Alpha * strength });
            }
        }
    }

    private void DrawArrow(Frame frame, Vector2 middle, float direction, Color color)
    {
        float half = look.ArrowSize / 2f;
        Vector2 line = new(look.ArrowSize * LineShare * direction, 0f);
        arrow.Clear();
        Add(new Vector2(-half * direction, half));
        Add(new Vector2((half * direction) - line.X, 0f));
        Add(new Vector2(-half * direction, -half));

        Ribbon ribbon = new()
        {
            HotColor = color,
            Heat = 0f,
            LightCover = 1f,
            Look = new PaintingLook { HasHardEdges = true },
            IsBelowOthers = true,
        };
        frame.Draw(ribbon, CollectionsMarshal.AsSpan(arrow));

        void Add(Vector2 corner)
        {
            arrow.Add(new RibbonEdge(RoomShapes.ToWorld(middle + corner, AboveGround), RoomShapes.ToWorld(middle + corner + line, AboveGround), color));
        }
    }
}
