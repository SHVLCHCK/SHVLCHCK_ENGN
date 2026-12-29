// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One water for Water.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct WaterUniforms
{
    /// <summary>How fast gusts run over the water, in units of the world for each second.</summary>
    private const float GustSpeed = 0.9f;

    /// <summary>The way of the wind, which is the middle of the ways of the ripples.</summary>
    private static readonly Vector2 Wind = new(0.825f, 0.565f);

    public Vector3 Eye;
    public float Height;
    public Vector3 Forward;
    public float HasLight;
    public Vector3 ToRightEdge;
    public float MirrorStrength;
    public Vector3 ToTopEdge;

    /// <summary>1 for a mirror of the world, 0 for one of the plain colors of the sky, and 2 for one of a painted sky.</summary>
    public float HasMirror;
    public Vector3 DeepLight;
    public float Bending;
    public Vector3 HalvingsPerUnit;
    public float ShoreDepth;
    public Vector3 SkyTop;
    public float HalvingsPerDegree;
    public Vector3 SkyHorizon;
    public float Glitter;
    public Vector2 PictureSize;
    public Vector2 GustStart;
    public float GustsPerUnit;
    public float GustStrength;
    public float HasRings;
    public float RingCellSize;
    public Vector2 RingsCorner;
    public Vector2 RingsPerUnit;
    public WaterRipples Ripples;

    /// <summary>What decides about the ripples when the game gave a wind.</summary>
    public WindUniforms LandWind;

    /// <summary>How strong the rain is that falls on it, and 0 without any.</summary>
    public float Rain;
    public float RainSeconds;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector2 UnusedByRain;

    /// <param name="water">The water.</param>
    /// <param name="surroundings">What it needs to know about the frame.</param>
    /// <param name="hasMirror">Whether the mirror of the frame is at its height. Without one, it mirrors only the sky.</param>
    /// <param name="hasSkyMap">Whether there is a picture of the sky for water without a mirror.</param>
    public static WaterUniforms From(in WaterInstance water, in WaterSurroundings surroundings, bool hasMirror, bool hasSkyMap)
    {
        CameraPose camera = surroundings.Camera;
        (Vector3 toRightEdge, Vector3 toTopEdge) = camera.GetWaysToEdges(surroundings.Size.AspectRatio);
        WaterLookPose look = water.Look;

        WaterUniforms uniforms = new()
        {
            Eye = camera.Eye!.Value,
            Height = water.Area.Height,
            Forward = camera.Forward,
            HasLight = surroundings.HasLight ? 1f : 0f,
            ToRightEdge = toRightEdge,
            MirrorStrength = look.Mirror,
            ToTopEdge = toTopEdge,
            HasMirror = hasMirror ? 1f : hasSkyMap ? 2f : 0f,
            DeepLight = look.DeepLight,
            Bending = look.Bending,
            HalvingsPerUnit = look.Halvings,
            ShoreDepth = look.ShoreDepth,
            SkyTop = GetColor(surroundings.Sky?.TopColor ?? surroundings.Background),
            HalvingsPerDegree = surroundings.Sky is SkyPose sky ? 1f / sky.HorizonDegrees : 0f,
            SkyHorizon = GetColor(surroundings.Sky?.HorizonColor ?? surroundings.Background),
            Glitter = look.Glitter,
            PictureSize = new Vector2(surroundings.Size.Width, surroundings.Size.Height),
            GustStart = -Wind * (water.Seconds * look.RippleSpeed * GustSpeed / look.GustSize),
            GustsPerUnit = 1f / look.GustSize,
            GustStrength = look.Gusts,
            Ripples = WaterRipples.At(look, water.Seconds, FindWindAngle(water.Wind)),
            LandWind = water.Wind,
        };

        if (water.Rings is WaterRings rings)
        {
            uniforms.HasRings = 1f;
            uniforms.RingCellSize = rings.CellSize;
            uniforms.RingsCorner = rings.Corner;
            uniforms.RingsPerUnit = Vector2.One / (new Vector2(rings.Columns, rings.Rows) * rings.CellSize);
        }

        return uniforms;
    }

    private static float FindWindAngle(in WindUniforms wind)
    {
        return wind.Velocity == Vector2.Zero ? WaterRipples.UsualWindAngle : MathF.Atan2(wind.Velocity.Y, wind.Velocity.X);
    }

    private static Vector3 GetColor(Color color)
    {
        return new Vector3(color.Red, color.Green, color.Blue);
    }
}
