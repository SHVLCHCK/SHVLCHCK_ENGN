// 270102_code
// 270102_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Where a <see cref="LivingPicture"/> is, for LivingPicture.vert.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct LivingPicturePlacement
{
    public Vector4 Center;

    /// <summary>The way from its left to its right edge.</summary>
    public Vector4 Right;

    /// <summary>The way from its lower to its upper edge.</summary>
    public Vector4 Up;

    public static LivingPicturePlacement From(in LivingPicture picture)
    {
        Quaternion rotation = Quaternion.Normalize(picture.Rotation);
        return new LivingPicturePlacement
        {
            Center = new Vector4(picture.Position, 1f),
            Right = new Vector4(Vector3.Transform(new Vector3(picture.Size.X, 0f, 0f), rotation), 0f),
            Up = new Vector4(Vector3.Transform(new Vector3(0f, picture.Size.Y, 0f), rotation), 0f),
        };
    }
}

/// <summary>What a <see cref="LivingPicture"/> shows in this moment, for LivingPicture.frag.hlsl. The fields are in the same order there.</summary>
/// <remarks>
/// Places in the picture go from 0 to 1, right and down. Places of bits are in heights of the picture, right and up from its lower left corner.
/// All movement is worked out here, once for each picture, so that the shader has little to do for each pixel.
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct LivingPictureUniforms
{
    /// <summary>Lower pictures do not show their small movements.</summary>
    public const float LeastPixelsForDetails = 48f;

    private const float FullTurn = MathF.Tau;

    /// <summary>How many seconds are between the movements of two pictures at most.</summary>
    private const float SecondsBetweenSeeds = 500f;

    /// <summary>Left, top, width and height on the texture, as parts of it.</summary>
    public Vector4 Region;

    /// <summary>The middles of the first and the last pixel of the region. What is beside them belongs to another picture.</summary>
    public Vector4 Inside;

    /// <summary>The middle of what one sees, which part of the picture it is, and how wide the picture is for its height.</summary>
    public Vector4 View;

    /// <summary>The form, the strength, the turns from top to bottom, and the turns that went by.</summary>
    public Vector4 Ripple;

    public Vector4 Tint;

    /// <summary>Red, green, blue, and how strong it is now.</summary>
    public Vector4 GlowColor;

    /// <summary>How far the glow reaches, how bright the bits, the eyes and the shine are, how strong their halo is, and the time.</summary>
    public Vector4 Numbers;

    /// <summary>Red, green, blue, and how strong it is now.</summary>
    public Vector4 ShineColor;

    /// <summary>The direction in which it goes, how far it is from the middle, and how wide.</summary>
    public Vector4 ShinePlace;

    /// <summary>Red, green, blue, and the form.</summary>
    public Vector4 BitColor;

    /// <summary>Red, green, blue, and how many bits there are.</summary>
    public Vector4 BitEdgeColor;

    /// <summary>The place and the size of each eye, and how strong it glows now.</summary>
    public EyeList Eyes;

    /// <summary>Red, green and blue of each eye.</summary>
    public EyeList EyeColors;

    /// <summary>The place and the size of each bit, and how much one sees of it now.</summary>
    public BitList Bits;

    /// <param name="picture">The picture.</param>
    /// <param name="pixelsHigh">About how many pixels high it is on the screen.</param>
    public static LivingPictureUniforms From(in LivingPicture picture, float pixelsHigh)
    {
        LivingPictureLook look = picture.Look ?? LivingPictureLook.Still;
        float aspect = MathF.Abs(picture.Size.X) / MathF.Max(MathF.Abs(picture.Size.Y), 0.0001f);
        float seconds = FindTime(picture);
        bool hasDetails = !picture.IsCalm && pixelsHigh >= LeastPixelsForDetails;

        LivingPictureUniforms uniforms = new()
        {
            Tint = new Vector4(picture.Tint.Red, picture.Tint.Green, picture.Tint.Blue, picture.Tint.Alpha),
            Numbers = new Vector4(1f, picture.Brightness, picture.Halo, seconds),
        };
        uniforms.TakeRegion(picture);
        uniforms.TakeGlow(look.Glow, seconds);
        float ripple = hasDetails && look.Ripple is not null ? look.Ripple.Strength : 0f;
        uniforms.TakeView(look.View, ripple, aspect, seconds, picture.IsCalm);

        if (!picture.IsCalm)
        {
            uniforms.TakeShine(picture.Shine, aspect, seconds);
        }

        if (hasDetails)
        {
            uniforms.TakeRipple(look.Ripple, seconds);
            uniforms.TakeEyes(picture.Eyes, look.EyeColor, seconds);
            uniforms.TakeBits(look.Bits, aspect, seconds, picture.Seed);
        }

        return uniforms;
    }

    /// <summary>The way of the light over a picture. It leans a little, like the light on a sheet of metal that somebody tilts.</summary>
    public static Vector2 ShineDirection { get; } = Vector2.Normalize(new Vector2(1f, -0.45f));

    /// <summary>Gives the time of a picture. Pictures with different numbers are at different moments.</summary>
    public static float FindTime(in LivingPicture picture)
    {
        return picture.Seconds + (picture.Seed * SecondsBetweenSeeds);
    }

    /// <summary>Gives how far from the middle the light is when it just begins or ends, in heights of the picture.</summary>
    public static float FindReachOfShine(LivingShine shine, float aspect)
    {
        return (((aspect * ShineDirection.X) - ShineDirection.Y) / 2f) + (shine.Width * 1.5f);
    }

    /// <summary>Gives how far from the middle the light is now, in heights of the picture. It comes from far away, so that things beside the picture catch it too.</summary>
    public static float FindPlaceOfShine(LivingShine shine, float aspect, float seconds)
    {
        float share = seconds % shine.SecondsBetween / shine.Seconds;
        float between = shine.SecondsBetween / shine.Seconds;
        float nearest = share - 0.5f > between / 2f ? share - between : share;
        float reach = FindReachOfShine(shine, aspect);
        return float.Lerp(-reach, reach, nearest);
    }

    /// <summary>Gives a wave from 0 to 1 that takes this long.</summary>
    private static float Breathe(float seconds, float length)
    {
        return 0.5f + (0.5f * MathF.Sin(seconds * FullTurn / length));
    }

    private static Vector4 WithColor(Color color, float last)
    {
        return new Vector4(color.Red, color.Green, color.Blue, last);
    }

    private void TakeRegion(in LivingPicture picture)
    {
        Texture texture = picture.Texture;
        PixelRegion region = picture.Region ?? new PixelRegion(0, 0, texture.Width, texture.Height);
        Vector2 size = new(texture.Width, texture.Height);
        Vector2 start = new(region.X, region.Y);
        Vector2 length = new(region.Width, region.Height);
        Region = new Vector4(start / size, length.X / size.X, length.Y / size.Y);
        Vector2 first = (start + new Vector2(0.5f)) / size;
        Vector2 last = (start + length - new Vector2(0.5f)) / size;
        Inside = new Vector4(first, last.X, last.Y);
    }

    /// <summary>Finds what one sees now. The view stays so far from the edges that not even the ripples show what is beside the picture.</summary>
    private void TakeView(LivingView? view, float ripple, float aspect, float seconds, bool isCalm)
    {
        // A ripple needs a little room, also when the view stands still.
        float leastZoom = 1f / (1f - (2f * ripple));
        float zoom = leastZoom;
        Vector2 way = default;

        if (view is not null)
        {
            float time = isCalm ? 0f : seconds * view.Speed;
            float share = isCalm ? 0f : Breathe(time, length: 31f);
            zoom = MathF.Max(float.Lerp(view.LeastZoom, MathF.Max(view.GreatestZoom, view.LeastZoom), share), leastZoom);
            way = isCalm ? default : new Vector2(MathF.Sin(time * FullTurn / 20f), MathF.Sin(time * FullTurn / 27f));
        }

        float shown = 1f / zoom;
        float room = MathF.Max(((1f - shown) / 2f) - ripple, 0f);
        View = new Vector4(new Vector2(0.5f) + (way * room), shown, aspect);
    }

    private void TakeRipple(LivingRipple? ripple, float seconds)
    {
        if (ripple is not null)
        {
            Ripple = new Vector4((float)ripple.Form, ripple.Strength, ripple.Waves * FullTurn, seconds * ripple.Speed * FullTurn);
        }
    }

    private void TakeGlow(LivingGlow? glow, float seconds)
    {
        if (glow is not null)
        {
            GlowColor = WithColor(glow.Color, float.Lerp(glow.Least, glow.Most, Breathe(seconds, glow.Seconds)));
            Numbers.X = glow.Reach;
        }
    }

    private void TakeShine(LivingShine? shine, float aspect, float seconds)
    {
        if (shine is null)
        {
            return;
        }

        float place = FindPlaceOfShine(shine, aspect, seconds);

        if (MathF.Abs(place) > FindReachOfShine(shine, aspect))
        {
            return;
        }

        ShineColor = WithColor(shine.Color, shine.Strength);
        ShinePlace = new Vector4(ShineDirection, place, shine.Width);
    }

    private void TakeEyes(IReadOnlyList<LivingEye>? eyes, Color? usualColor, float seconds)
    {
        for (int index = 0; index < (eyes?.Count ?? 0); index++)
        {
            LivingEye eye = eyes![index];

            if ((eye.Color ?? usualColor) is Color color)
            {
                // All eyes of a picture pulse together, because most of them belong to one creature.
                float pulse = 0.55f + (0.45f * Breathe(seconds, length: 2.6f));
                Eyes[index] = new Vector4(eye.X, eye.Y, eye.Size, pulse * color.Alpha);
                EyeColors[index] = WithColor(color, 1f);
            }
        }
    }

    private void TakeBits(LivingBits? bits, float aspect, float seconds, float seed)
    {
        if (bits is null)
        {
            return;
        }

        BitColor = WithColor(bits.Color, (float)bits.Form);
        BitEdgeColor = WithColor(bits.EdgeColor ?? bits.Color, bits.Count);

        for (int index = 0; index < bits.Count; index++)
        {
            Bits[index] = FindBit(bits, index, aspect, seconds, (int)(seed * short.MaxValue));
        }
    }

    /// <summary>Finds where a bit is now. At the end of its way, it begins another one at another place.</summary>
    private static Vector4 FindBit(LivingBits bits, int index, float aspect, float seconds, int picture)
    {
        const int NumbersPerBit = 4;
        int row = (picture * LivingBits.MostBits) + index;
        float size = bits.Size * float.Lerp(0.6f, 1.4f, SteadyNoise.FindNumber(row, 0));
        float speed = bits.Speed * float.Lerp(0.7f, 1.3f, SteadyNoise.FindNumber(row, 1));
        float length = bits.Way switch
        {
            LivingBitWay.Aside => aspect + (2f * size),
            LivingBitWay.Inward => 1f,
            _ => 1f + (2f * size),
        };

        float travel = (seconds * speed / length) + SteadyNoise.FindNumber(row, 2);
        float round = MathF.Floor(travel);
        float share = travel - round;
        float start = SteadyNoise.FindNumber(row, ((long)round * NumbersPerBit) + NumbersPerBit);
        float swing = 0.03f * MathF.Sin((seconds * float.Lerp(0.6f, 1.4f, start)) + index);

        Vector2 place = bits.Way switch
        {
            LivingBitWay.Up => new Vector2((start * aspect) + swing, (share * length) - size),
            LivingBitWay.Down => new Vector2((start * aspect) + swing, 1f + size - (share * length)),
            LivingBitWay.Aside => new Vector2((share * length) - size, start + swing),
            _ => FindPlaceOnSpiral(start, share, aspect),
        };

        // It comes and goes softly, and it twinkles a little.
        float fade = MathF.Min(MathF.Min(share, 1f - share) * 5f, 1f);
        float twinkle = 0.8f + (0.2f * MathF.Sin((seconds * 3.1f) + (index * 1.7f)));
        return new Vector4(place, size, bits.Strength * fade * twinkle);
    }

    private static Vector2 FindPlaceOnSpiral(float start, float share, float aspect)
    {
        const float Turns = 0.7f;
        (float sine, float cosine) = MathF.SinCos((start + (share * Turns)) * FullTurn);
        float distance = 0.62f * (1f - share);
        return new Vector2((aspect / 2f) + (cosine * distance * MathF.Max(aspect, 1f)), 0.5f + (sine * distance));
    }

    /// <summary>One value for each eye.</summary>
    [InlineArray(LivingEye.MostEyes)]
    internal struct EyeList
    {
        private Vector4 first;
    }

    /// <summary>One value for each bit.</summary>
    [InlineArray(LivingBits.MostBits)]
    internal struct BitList
    {
        private Vector4 first;
    }
}
