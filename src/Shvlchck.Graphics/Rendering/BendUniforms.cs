// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>How something bends the picture, for Bend.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct BendUniforms
{
    /// <summary>How far behind it something must be to be bent fully, as a part of its size. So nothing jumps while it moves through.</summary>
    private const float SoftnessForSize = 0.25f;

    public Vector2 HalfSize;
    public float Strength;
    public float Shape;
    public float RingWidth;
    public float WaveLength;
    public float Seconds;
    public float BlockSize;
    public Vector2 BlockStart;
    public float PixelsPerUnit;
    public float OwnDistance;
    public float Softness;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector3 Unused;

    /// <param name="bend">What bends the picture.</param>
    /// <param name="surroundings">What it needs to know about the frame.</param>
    public static BendUniforms From(in Bend bend, in BendSurroundings surroundings)
    {
        CameraPose camera = surroundings.Camera;

        return new BendUniforms
        {
            HalfSize = Vector2.Max(bend.Size / 2f, new Vector2(0.0001f)),
            Strength = bend.Strength,
            Shape = (float)bend.Shape,
            RingWidth = MathF.Max(bend.RingWidth, 0.0001f),
            WaveLength = bend.WaveLength,
            Seconds = bend.Seconds,
            BlockSize = bend.PixelSize,
            BlockStart = FindBlockStart(bend),
            PixelsPerUnit = surroundings.Size.Height / camera.GetViewHeightAt(bend.Position),
            OwnDistance = camera.GetDistance(bend.Position),
            Softness = surroundings.HasDistances ? MathF.Max(MathF.Max(bend.Size.X, bend.Size.Y) * SoftnessForSize, 0.0001f) : 0f,
        };
    }

    /// <summary>The pixels of all art in the world are in the same rows, so they do not begin at the center of what bends.</summary>
    private static Vector2 FindBlockStart(in Bend bend)
    {
        return bend.PixelSize == 0f
            ? Vector2.Zero
            : new Vector2(FindBlockStart(bend.Position.X, bend.PixelSize), FindBlockStart(bend.Position.Y, bend.PixelSize));
    }

    private static float FindBlockStart(double place, double blockSize)
    {
        return (float)((Math.Floor(place / blockSize) * blockSize) - place);
    }
}
