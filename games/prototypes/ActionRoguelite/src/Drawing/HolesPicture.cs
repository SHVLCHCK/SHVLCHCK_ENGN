// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Digging;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws the holes that she digs: a ring of soil around a dark middle. They open and close softly.</summary>
internal sealed class HolesPicture
{
    private const int Sides = 28;

    /// <summary>The soil is not a perfect ring.</summary>
    private const float Unevenness = 0.16f;

    /// <summary>High enough above soft ground not to flicker, and below the signs of attacks.</summary>
    private const float AboveGround = 0.014f;

    private readonly HoleLook look;
    private readonly MeshInstance rim;
    private readonly MeshInstance inside;
    private readonly List<ShownHole> shown = [];

    /// <param name="look">How they look.</param>
    /// <param name="reach">How far a hole reaches from its middle, in tiles.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    public HolesPicture(HoleLook look, float reach, GameData data, GraphicsDevice graphics)
    {
        this.look = look;
        SurfaceBuilder soil = new(tilesPerPicture: 1f);
        SurfaceBuilder dark = new(tilesPerPicture: 1f);
        soil.AddStrip(CreateRing(reach + look.RimWidth, 0f, 0.7f, Unevenness), CreateRing(reach + (look.RimWidth / 2f), look.RimHeight, 1f, Unevenness / 2f));
        soil.AddStrip(CreateRing(reach + (look.RimWidth / 2f), look.RimHeight, 1f, Unevenness / 2f), CreateRing(reach, 0f, 0.55f, 0f));
        dark.AddStrip(CreateRing(reach, 0f, 1f, 0f), CreateRing(reach * 0.72f, 0f, 0.35f, 0f));
        dark.AddStrip(CreateRing(reach * 0.72f, 0f, 0.35f, 0f), CreateRing(0f, 0f, 0.1f, 0f));
        rim = new MeshInstance(graphics.CreateMesh(soil.Create()), graphics.CreateTexture(Image.Load(data, look.Rim)));
        inside = new MeshInstance(graphics.CreateMesh(dark.Create()), new Material { Color = look.Inside, Roughness = 1f });
    }

    /// <summary>Forgets all holes, because another visit begins.</summary>
    public void Clear()
    {
        shown.Clear();
    }

    /// <summary>Lets new holes open and old ones close.</summary>
    public void Step(ReadOnlySpan<DugHole> holes, float seconds)
    {
        float part = seconds / look.SecondsToOpen;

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

    public void Draw(Frame frame, float blend)
    {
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
    private static SurfaceCorner[] CreateRing(float radius, float height, float brightness, float unevenness)
    {
        SurfaceCorner[] ring = new SurfaceCorner[Sides + 1];

        for (int index = 0; index <= Sides; index++)
        {
            float angle = index % Sides * MathF.Tau / Sides;
            (float sine, float cosine) = MathF.SinCos(angle);
            float uneven = 1f + (unevenness * MathF.Sin(angle * 5f) * MathF.Cos((angle * 3f) + 1f));
            ring[index] = SurfaceCorner.OnGround(RoomShapes.ToWorld(new Vector2(cosine, sine) * radius * uneven, height), brightness);
        }

        return ring;
    }

    private readonly record struct ShownHole(int Number, Vector2 Place, float Size, float PreviousSize);
}
