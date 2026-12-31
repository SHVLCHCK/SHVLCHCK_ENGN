// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws the ways that lead on: a wooden frame with a sign above it, and bars that rise out of the ground while a fight goes on.</summary>
internal sealed class WaysPicture
{
    /// <summary>In tiles: how far the frame stands out of the wall, and how far behind its front the bars and the light are.</summary>
    private const float StandsOut = 0.05f;
    private const float BarsBehind = 0.2f;
    private const float LightBehind = 0.35f;

    /// <summary>In tiles: how far the light of an open way reaches, and how high it is.</summary>
    private const float LightReach = 2.6f;
    private const float LightHeight = 0.7f;

    /// <summary>How high the two bars that lie across the others are, as parts of the opening.</summary>
    private static readonly float[] CrossBars = [0.28f, 0.78f];

    private readonly WayLook look;
    private readonly Mesh box;
    private readonly Material wood;
    private readonly Material bars;
    private readonly Dictionary<string, Texture> signs;
    private float openShare;

    /// <param name="look">How the ways look.</param>
    /// <param name="signs">The signs by the kinds of the rooms.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="graphics">The graphics card.</param>
    public WaysPicture(WayLook look, IReadOnlyDictionary<string, SignEntry> signs, PictureShelf shelf, GraphicsDevice graphics)
    {
        this.look = look;
        this.signs = signs.ToDictionary(sign => sign.Key, sign => shelf.Get(sign.Value.Picture));
        box = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        wood = new Material { Color = look.Wood, Roughness = 1f };
        bars = new Material { Color = look.Bars, Roughness = 1f };
    }

    /// <summary>Shows the ways of another visit as they are, without moving.</summary>
    public void Begin(RoomWays ways)
    {
        openShare = ways.AreOpen ? 1f : 0f;
    }

    public void Step(RoomWays ways, float seconds)
    {
        float change = seconds / look.SecondsToMove;
        openShare = Math.Clamp(openShare + (ways.AreOpen ? change : -change), 0f, 1f);
    }

    /// <summary>Draws all ways.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="ways">The ways.</param>
    /// <param name="kinds">What is behind each of them, from left to right.</param>
    /// <param name="camera">The camera, because a sign stands upright and must not look too low.</param>
    public void Draw(Frame frame, RoomWays ways, IReadOnlyList<string> kinds, Camera camera)
    {
        for (int way = 0; way < ways.Exits.Count; way++)
        {
            RoomExit exit = ways.Exits[way];
            DrawFrame(frame, exit);
            DrawBars(frame, exit);
            DrawSign(frame, exit, kinds[way], camera);
            DrawLight(frame, exit);
        }
    }

    private void DrawFrame(Frame frame, in RoomExit exit)
    {
        float thick = look.WoodThickness;
        float front = exit.Row + (thick / 2f) - StandsOut;

        foreach (float x in (ReadOnlySpan<float>)[exit.Left + (thick / 2f), exit.Left + exit.Width - (thick / 2f)])
        {
            DrawBox(frame, wood, new Vector2(x, front), look.Height / 2f, new Vector3(thick, look.Height, thick));
        }

        DrawBox(
            frame, wood, new Vector2(exit.Threshold.X, front), look.Height + (thick / 2f), new Vector3(exit.Width + thick, thick, thick + StandsOut));
    }

    /// <summary>The bars rise out of the ground, which hides their lower part until then.</summary>
    private void DrawBars(Frame frame, in RoomExit exit)
    {
        if (openShare >= 1f)
        {
            return;
        }

        float below = openShare * look.Height;
        float row = exit.Row + BarsBehind;
        float wide = exit.Width - (2f * look.WoodThickness);
        int count = Math.Max((int)MathF.Round(wide / look.BarsApart) - 1, 1);

        for (int bar = 1; bar <= count; bar++)
        {
            float x = exit.Left + look.WoodThickness + (wide * bar / (count + 1));
            DrawBox(frame, bars, new Vector2(x, row), (look.Height / 2f) - below, new Vector3(look.BarThickness, look.Height, look.BarThickness));
        }

        foreach (float share in CrossBars)
        {
            float height = (look.Height * share) - below;
            DrawBox(
                frame, bars, new Vector2(exit.Threshold.X, row - (look.BarThickness / 2f)), height, new Vector3(wide, look.BarThickness * 0.8f, look.BarThickness * 0.6f));
        }
    }

    /// <summary>Its light depends on nothing around it, so that nobody has to guess what it says.</summary>
    private void DrawSign(Frame frame, in RoomExit exit, string kind, Camera camera)
    {
        Texture picture = signs[kind];
        Vector3 place = RoomShapes.ToWorld(exit.Threshold - (Vector2.UnitY * StandsOut * 2f), look.Height + look.WoodThickness + look.SignAbove);
        float height = look.SignHeight * camera.GetUprightStretch(place, frame.ScreenSize);

        frame.Draw(new Sprite(new SpriteSheet(picture, 1f))
        {
            Position = place,
            Size = new Vector2(look.SignHeight * picture.Width / picture.Height, height),
            Facing = SpriteFacing.Upright,
            Tint = Mix(look.ClosedSign, Color.White, openShare),
        });
    }

    private void DrawLight(Frame frame, in RoomExit exit)
    {
        if (openShare > 0f && look.LightStrength > 0f)
        {
            frame.Draw(new Lamp(LightReach)
            {
                Position = RoomShapes.ToWorld(exit.Threshold + (Vector2.UnitY * LightBehind), LightHeight),
                Color = look.Light,
                Strength = look.LightStrength * openShare,
            });
        }
    }

    private void DrawBox(Frame frame, Material material, Vector2 place, float height, Vector3 size)
    {
        frame.Draw(new MeshInstance(box, material) { Position = RoomShapes.ToWorld(place, height), Scale = size });
    }

    private static Color Mix(Color from, Color to, float share)
    {
        return new Color(float.Lerp(from.Red, to.Red, share), float.Lerp(from.Green, to.Green, share), float.Lerp(from.Blue, to.Blue, share));
    }
}
