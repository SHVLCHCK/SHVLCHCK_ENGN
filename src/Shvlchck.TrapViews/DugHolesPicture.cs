// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.Traps;

namespace Shvlchck.TrapViews;

/// <summary>Draws dug holes in a 3D world: a ring of soil around a dark middle. They open and close softly.</summary>
/// <example>
/// <code>
/// DugHolesPicture picture = new(look, holes.Reach, context.Data, context.Graphics);
/// // In each step:
/// picture.Step(holes.All, seconds);
/// // In each picture:
/// picture.Draw(frame, blend);
/// </code>
/// </example>
public sealed class DugHolesPicture
{
    private const int Sides = 28;

    /// <summary>The soil is not a perfect ring.</summary>
    private const float Unevenness = 0.16f;

    /// <summary>High enough above soft ground not to flicker, and below the signs of attacks.</summary>
    private const float AboveGround = 0.014f;

    private readonly DugHoleLook look;
    private readonly MeshInstance rim;
    private readonly MeshInstance inside;
    private readonly List<ShownHole> shown = [];

    /// <summary>Makes the shape of a hole.</summary>
    /// <param name="look">How they look.</param>
    /// <param name="reach">How far a hole reaches from its middle, in tiles.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    public DugHolesPicture(DugHoleLook look, float reach, GameData data, GraphicsDevice graphics)
    {
        this.look = look;
        RoomSurfaceBuilder soil = new(tilesPerPicture: 1f);
        RoomSurfaceBuilder dark = new(tilesPerPicture: 1f);
        soil.AddStrip(CreateRing(reach + look.RimWidth, 0f, 0.7f, Unevenness), CreateRing(reach + (look.RimWidth / 2f), look.RimHeight, 1f, Unevenness / 2f));
        soil.AddStrip(CreateRing(reach + (look.RimWidth / 2f), look.RimHeight, 1f, Unevenness / 2f), CreateRing(reach, 0f, 0.55f, 0f));
        dark.AddStrip(CreateRing(reach, 0f, 1f, 0f), CreateRing(reach * 0.72f, 0f, 0.35f, 0f));
        dark.AddStrip(CreateRing(reach * 0.72f, 0f, 0.35f, 0f), CreateRing(0f, 0f, 0.1f, 0f));
        rim = new MeshInstance(graphics.CreateMesh(soil.Build()), graphics.CreateTexture(Image.Load(data, look.Rim)));
        inside = new MeshInstance(graphics.CreateMesh(dark.Build()), new Material { Color = look.Inside, Roughness = 1f });
    }

    /// <summary>Forgets all holes, because another room begins.</summary>
    public void Clear()
    {
        shown.Clear();
    }

    /// <summary>Lets new holes open and old ones close.</summary>
    /// <param name="holes">The holes that are there, from <see cref="DugHoles.All"/>.</param>
    /// <param name="stepSeconds">How long the step is.</param>
    public void Step(ReadOnlySpan<DugHole> holes, float stepSeconds)
    {
        float part = stepSeconds / look.SecondsToOpen;

        for (int index = shown.Count - 1; index >= 0; index--)
        {
            ShownHole hole = shown[index];
            float size = Math.Clamp(hole.Size + (IsThere(holes, hole.Number) ? part : -part), 0f, 1f);
            shown[index] = hole with { Size = size, PreviousSize = hole.Size };

            if (size <= 0f)
            {
                shown.RemoveAt(index);
            }
        }

        // A hole has the highest number when it is new.
        foreach (DugHole hole in holes)
        {
            if (!IsShown(hole.Number))
            {
                shown.Add(new ShownHole(hole.Number, hole.Place, MathF.Min(part, 1f), 0f));
            }
        }
    }

    /// <summary>Draws all holes. Call it after the ground.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="blend">How far the picture is between the last two steps, which is <see cref="Frame.Blend"/>.</param>
    public void Draw(Frame frame, float blend)
    {
        ArgumentNullException.ThrowIfNull(frame);

        foreach (ShownHole hole in shown)
        {
            float size = float.Lerp(hole.PreviousSize, hole.Size, blend);

            if (size <= 0f)
            {
                continue;
            }

            Vector3 place = RoomShapes.ToWorld(hole.Place, AboveGround);
            Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, hole.Number);
            Vector3 scale = new(size, 1f, size);
            frame.Draw(inside with { Position = place, Rotation = turn, Scale = scale });
            frame.Draw(rim with { Position = place, Rotation = turn, Scale = scale });
        }
    }

    private static bool IsThere(ReadOnlySpan<DugHole> holes, int number)
    {
        foreach (DugHole hole in holes)
        {
            if (hole.Number == number)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsShown(int number)
    {
        foreach (ShownHole hole in shown)
        {
            if (hole.Number == number)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A way around the hole, counterclockwise as seen from above.</summary>
    private static RoomSurfaceCorner[] CreateRing(float radius, float height, float brightness, float unevenness)
    {
        RoomSurfaceCorner[] ring = new RoomSurfaceCorner[Sides + 1];

        for (int index = 0; index <= Sides; index++)
        {
            float angle = index % Sides * MathF.Tau / Sides;
            (float sine, float cosine) = MathF.SinCos(angle);
            float uneven = 1f + (unevenness * MathF.Sin(angle * 5f) * MathF.Cos((angle * 3f) + 1f));
            ring[index] = RoomSurfaceCorner.OnGround(RoomShapes.ToWorld(new Vector2(cosine, sine) * radius * uneven, height), brightness);
        }

        return ring;
    }

    private readonly record struct ShownHole(int Number, Vector2 Place, float Size, float PreviousSize);
}
