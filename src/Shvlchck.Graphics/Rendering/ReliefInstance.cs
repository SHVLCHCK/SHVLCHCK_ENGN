// 270102_code
// 270102_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What the graphics card needs to draw one <see cref="Relief"/>, for Relief.vert.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct ReliefInstance
{
    /// <summary>The center, and the number that makes its cracks different.</summary>
    public Vector4 CenterAndSeed;

    /// <summary>The direction to its right side with a length of 1, and how steep its edge is.</summary>
    public Vector4 RightAndDepth;

    /// <summary>The direction to its top with a length of 1, and how wide its edge is.</summary>
    public Vector4 UpAndBevel;

    /// <summary>Half its width and height, the size of its corners, and how wide a frame is.</summary>
    public Vector4 Form;

    /// <summary>Where the light is, and how far its own light or shadow goes on beyond the shape.</summary>
    public Vector4 LightAndReach;

    /// <summary>Left, top, width and height of a sign on the texture, as parts of it.</summary>
    public Vector4 SignArea;

    /// <summary>The size of the pattern, how deep it is, how much it glows, and the time.</summary>
    public Vector4 Pattern;

    /// <summary>How polished it is, how much it shimmers, how bright its light is, and how strong the soft light around that is.</summary>
    public Vector4 Shine;

    /// <summary>A place in the middle of the band of light, and its width.</summary>
    public Vector4 BandPlace;

    /// <summary>The direction across the band, and how strong it is.</summary>
    public Vector4 BandDirection;

    public PackedColor Color;

    public PackedColor SecondColor;

    public PackedColor GlowColor;

    public PackedColor BandColor;

    public uint Shape;

    public uint Material;

    public uint PatternKind;

    /// <summary>How much one sees of it, from 0 to 255.</summary>
    public uint Strength;

    public readonly Vector3 Center => new(CenterAndSeed.X, CenterAndSeed.Y, CenterAndSeed.Z);

    /// <summary>Whether it gives light to the picture of what shines.</summary>
    public readonly bool Shines => Shine.Z > 0f && (Material == (uint)ReliefMaterial.Light || Pattern.Z > 0f || BandDirection.W > 0f);

    public static ReliefInstance From(in Relief relief)
    {
        ReliefLook look = relief.Look;
        Quaternion rotation = Quaternion.Normalize(relief.Rotation);
        Vector3 right = Vector3.Transform(Vector3.UnitX, rotation);
        Vector3 up = Vector3.Transform(Vector3.UnitY, rotation);
        Vector2 size = Vector2.Abs(relief.Size);
        float scale = relief.Scale;
        LightBand band = relief.Band ?? default;

        ReliefInstance instance = new()
        {
            CenterAndSeed = new Vector4(relief.Position, relief.Seed),
            RightAndDepth = new Vector4(right, (look.Depth ?? 1f)),
            UpAndBevel = new Vector4(up, (look.Bevel ?? 0f) * scale),
            Form = new Vector4(size / 2f, (look.Corner ?? 0f) * scale, (look.Border ?? 0f) * scale),
            LightAndReach = new Vector4(
                relief.LightPlace ?? FindUsualLight(relief.Position, right, up, size), look.Material is ReliefMaterial.Light or ReliefMaterial.Shadow ? (look.Reach ?? 0f) * scale : 0f),
            Pattern = new Vector4((look.PatternSize ?? 10f) * scale, (look.PatternStrength ?? 0.5f), (look.PatternGlow ?? 0f), relief.Seconds),
            Shine = new Vector4((look.Gloss ?? 0.5f), (look.Foil ?? 0f), relief.Brightness, relief.Halo),
            BandPlace = new Vector4(band.Place, MathF.Max(band.Width, 0.0001f)),
            BandDirection = new Vector4(band.Direction, band.Strength),
            Color = PackedColor.From(relief.Color),
            SecondColor = PackedColor.From(relief.SecondColor),
            GlowColor = PackedColor.From(relief.GlowColor),
            BandColor = PackedColor.From(band.Color),
            Shape = (uint)look.Shape,
            Material = (uint)look.Material,
            PatternKind = (uint)(look.Pattern ?? ReliefPattern.None),
            Strength = (uint)MathF.Round(relief.Strength * byte.MaxValue),
        };

        if (look.Shape == ReliefShape.Sign)
        {
            instance.UseSign(relief.Signs!, relief.Sign!, size);
        }

        return instance;
    }

    /// <summary>The square of a sign has room around it on the texture. The size of the corners, which a sign does not have, says how far distances reach.</summary>
    private void UseSign(SignSheet signs, string name, Vector2 size)
    {
        PixelRegion region = signs.FindRegion(name);
        Texture texture = signs.Sheet.Texture;
        SignArea = new Vector4(
            (region.X + SignSheet.Reach) / (float)texture.Width,
            (region.Y + SignSheet.Reach) / (float)texture.Height,
            SignSheet.PixelsPerSign / (float)texture.Width,
            SignSheet.PixelsPerSign / (float)texture.Height);
        Form.Z = MathF.Min(size.X, size.Y) * SignSheet.Reach / SignSheet.PixelsPerSign;
    }

    private static Vector3 FindUsualLight(Vector3 center, Vector3 right, Vector3 up, Vector2 size)
    {
        float distance = MathF.Max(size.X, size.Y) * 2f;
        return center + (((right * -0.5f) + (up * 0.8f) + Vector3.Cross(right, up)) * distance);
    }
}
