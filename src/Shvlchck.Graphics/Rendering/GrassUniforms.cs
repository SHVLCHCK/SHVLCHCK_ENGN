// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What all blades of a meadow share, for Grass.vert.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct GrassUniforms
{
    public WindUniforms Wind;

    /// <summary>Where the viewer is. The renderer fills in this and the next two for each view.</summary>
    public Vector3 Eye;

    /// <summary>How much of the world one pixel covers, for each unit of the distance. 0 for a flat view.</summary>
    public float PixelSize;

    /// <summary>The direction that points right on the picture.</summary>
    public Vector3 Right;
    public float FullDistance;
    public Vector3 RootColor;
    public float Reach;
    public Vector3 TipColor;
    public float Amount;
    public Vector3 DryColor;
    public float Dryness;
    public float Height;
    public float HeightDifference;
    public float HalfWidth;
    public float Softness;
    public float Lean;
    public float Shine;
    public float PushCount;

    /// <summary>How many pieces a blade has. The renderer chooses it for each group.</summary>
    public float Segments;

    /// <summary>What the grass looks like from far away.</summary>
    public Vector3 GroundColor;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public float Unused;
    public GrassPushPlaces Pushes;
    public GrassPushStrengths PushStrengths;

    public static GrassUniforms From(GrassLook look, in WindPose wind, ReadOnlySpan<GrassPush> pushes)
    {
        GrassUniforms uniforms = new()
        {
            Wind = wind.Uniforms,
            FullDistance = look.FullDistance,
            RootColor = ToVector(look.RootColor),
            Reach = look.Reach,
            TipColor = ToVector(look.TipColor),
            Amount = look.Amount,
            DryColor = ToVector(look.DryColor),
            Dryness = look.Dryness,
            Height = look.Height,
            HeightDifference = look.HeightDifference,
            HalfWidth = look.Width / 2f,
            Softness = look.Softness,
            Lean = look.Lean,
            Shine = look.Shine,
            PushCount = pushes.Length,
            GroundColor = ToVector(look.GroundColor),
        };

        for (int index = 0; index < pushes.Length; index++)
        {
            uniforms.Pushes[index] = new Vector4(pushes[index].Position, pushes[index].Radius);
            uniforms.PushStrengths[index] = pushes[index].Strength;
        }

        return uniforms;
    }

    private static Vector3 ToVector(Color color)
    {
        return new Vector3(color.Red, color.Green, color.Blue);
    }
}

/// <summary>Where the things are that push the grass aside, and how large.</summary>
[InlineArray(Grass.MostPushes)]
internal struct GrassPushPlaces
{
    private Vector4 first;
}

/// <summary>How strong each of them is.</summary>
[InlineArray(Grass.MostPushes)]
internal struct GrassPushStrengths
{
    private float first;
}
