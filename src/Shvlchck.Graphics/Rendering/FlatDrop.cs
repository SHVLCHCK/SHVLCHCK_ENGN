// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One drop or flake for the graphics card. FlatFalling.vert.hlsl reads the fields in the same order.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct FlatDrop
{
    /// <summary>These are the numbers in FlatFalling.frag.hlsl.</summary>
    private const float Streak = 0f;
    private const float Flake = 1f;
    private const float Splash = 2f;
    private const float Ball = 3f;

    public Vector2 Place;

    /// <summary>Half of how wide it is, and of how long it is in its direction.</summary>
    public Vector2 HalfSize;

    /// <summary>Where it goes, with a length of 1.</summary>
    public Vector2 Direction;

    /// <summary>What it looks like, and how much of its time on the ground is over.</summary>
    public Vector2 KindAndAge;

    /// <summary>What makes it different from others, and how blurred its edge is.</summary>
    public Vector2 ChanceAndBlur;
    public PackedColor Color;

    /// <summary>Makes something that falls from the sky.</summary>
    /// <param name="kind">What it is.</param>
    /// <param name="shown">Where it is.</param>
    /// <param name="scale">How large it is. 1 is where the game is.</param>
    /// <param name="isDrawn">Whether it has hard edges as in a cartoon.</param>
    /// <param name="isNear">Whether it is close to the viewer, where it is blurred.</param>
    /// <param name="color">Its color.</param>
    /// <param name="seen">How much of it is seen.</param>
    /// <param name="glow">How much of the ash glows.</param>
    public static FlatDrop OfWeather(
        FallingKind kind, in FlatWeather.ShownDrop shown, float scale, bool isDrawn, bool isNear, Color color, float seen, float glow)
    {
        bool isLying = shown.Age > 0f;
        float larger = isDrawn ? 1.9f : 1f;
        FlatDrop drop = new()
        {
            Place = shown.Place,
            Direction = Vector2.UnitY,
            ChanceAndBlur = new Vector2(shown.Chance, isNear && !isDrawn ? 0.9f : 0.45f),
            KindAndAge = new Vector2(Flake, shown.Age),
        };

        if (kind == FallingKind.Rain && !isLying)
        {
            float speed = MathF.Max(shown.Way.Length(), 0.001f);
            float length = Math.Clamp(speed * 0.028f, 0.05f, 0.9f) * (isDrawn ? 0.75f : 1f);
            drop.Direction = shown.Way / speed;
            drop.HalfSize = new Vector2(0.017f * larger, length * (0.7f + (0.6f * shown.Chance))) * scale;
            drop.KindAndAge.X = Streak;
        }
        else if (kind == FallingKind.Rain)
        {
            drop.HalfSize = new Vector2(0.2f + (0.1f * shown.Chance)) * scale;
            drop.KindAndAge.X = Splash;
        }
        else
        {
            float radius = kind switch { FallingKind.Hail => 0.05f, FallingKind.Snow => 0.052f, _ => 0.045f };
            drop.HalfSize = new Vector2(radius * scale * (0.65f + (0.75f * shown.Chance * shown.Chance)) * larger);
            drop.KindAndAge.X = kind == FallingKind.Hail ? Ball : Flake;
            seen *= isLying ? 1f - shown.Age : 1f;

            if (!isLying && kind != FallingKind.Hail && FindBlurOfStorm(shown.Way.Length()) is > 0f and float longer)
            {
                drop.Direction = Vector2.Normalize(shown.Way);
                drop.HalfSize.Y += longer * scale;
            }

            // Some of the ash still glows. Another number than the chance would be needed to tell it from the size, so this takes its last part.
            bool isHot = kind == FallingKind.Ash && MathF.Abs((shown.Chance * 37f) % 1f) < glow;
            color = isHot ? new Color(1f, 0.55f, 0.18f, color.Alpha) : color;
        }

        drop.Color = PackedColor.From(color with { Alpha = color.Alpha * seen });
        return drop;
    }

    /// <summary>Gives how much longer a flake looks because it races along in a storm.</summary>
    private static float FindBlurOfStorm(float speed)
    {
        const float SlowestThatBlurs = 3f;
        const float SecondsOfBlur = 0.02f;
        const float Longest = 0.3f;
        return Math.Clamp((speed - SlowestThatBlurs) * SecondsOfBlur, 0f, Longest);
    }

    /// <summary>Makes a drop of a splash. It is longer when it is fast.</summary>
    public static FlatDrop OfSplash(in WaterLine.SplashDrop splash, Color color, in PaintingLook look)
    {
        float speed = splash.Speed.Length();
        float width = splash.Size * (look.PixelSize > 0f ? 1f : look.HasHardEdges ? 1.5f : 0.75f);
        return new FlatDrop
        {
            Place = splash.Place,
            Direction = speed > 0.01f ? splash.Speed / speed : Vector2.UnitY,
            HalfSize = new Vector2(width, width * (1f + MathF.Min(speed * 0.06f, 0.8f))),
            KindAndAge = new Vector2(Ball, 0f),
            ChanceAndBlur = new Vector2(splash.Number % 97 / 97f, 0.35f),
            Color = PackedColor.From(color with { Alpha = 0.9f }),
        };
    }
}
