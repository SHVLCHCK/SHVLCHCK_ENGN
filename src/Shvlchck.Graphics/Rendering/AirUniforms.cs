// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The fog and the beams of a frame for Air.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct AirUniforms
{
    /// <summary>A sea has no end, but the graphics card needs a number.</summary>
    private const float FarthestCorner = 1e9f;

    public Matrix4x4 WorldToShadow;
    public Vector3 Eye;
    public float FogTop;
    public Vector3 Forward;
    public float FogFadeHeight;
    public Vector3 ToRightEdge;
    public float FogHalvings;
    public Vector3 ToTopEdge;
    public float FogStrength;
    public Vector3 FogColor;
    public float FogLumps;
    public Vector2 FogOffset;
    public float LumpsPerUnit;
    public float WaterHeight;
    public Vector2 WaterLow;
    public Vector2 WaterHigh;
    public Vector3 TowardLight;
    public float BeamReach;
    public Vector3 BeamLight;
    public float BeamTowardLight;
    public Vector2 PictureSize;
    public float BeamDust;
    public float DustSeconds;
    public float IsLinear;
    public float IsOwnColors;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector2 Unused;

    /// <param name="frame">The frame. Its camera must have a perspective view.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="light">The light with its shadows, or null when there is none.</param>
    public static AirUniforms From(Frame frame, ScreenSize size, LightRenderer? light)
    {
        CameraPose camera = frame.CameraPose;
        (Vector3 toRightEdge, Vector3 toTopEdge) = camera.GetWaysToEdges(size.AspectRatio);
        AirUniforms uniforms = new()
        {
            Eye = camera.Eye!.Value,
            Forward = camera.Forward,
            ToRightEdge = toRightEdge,
            ToTopEdge = toTopEdge,
            PictureSize = new Vector2(size.Width, size.Height),
            IsLinear = frame.HasBrightLight ? 1f : 0f,

            // Without fog, a shader still divides by these.
            FogFadeHeight = 1f,
            FogHalvings = 1f,
            BeamReach = 1f,
        };
        uniforms.AddWater(frame.DrawList.Waters);

        if (frame.VisibleGroundFog is GroundFogPose fog)
        {
            uniforms.AddFog(fog, frame);
        }

        if (frame.VisibleSunbeams is SunbeamsPose beams && light is not null)
        {
            uniforms.AddBeams(beams, light.Light);
        }

        return uniforms;
    }

    /// <summary>Takes the first water below the viewer. The distances go on below its surface, and the fog must not.</summary>
    private void AddWater(ReadOnlySpan<WaterInstance> waters)
    {
        foreach (ref readonly WaterInstance water in waters)
        {
            if (water.Area.Height < Eye.Y)
            {
                WaterHeight = water.Area.Height;
                WaterLow = Vector2.Max(water.Area.Low, new Vector2(-FarthestCorner));
                WaterHigh = Vector2.Min(water.Area.High, new Vector2(FarthestCorner));
                return;
            }
        }
    }

    private void AddFog(in GroundFogPose fog, Frame frame)
    {
        Color color = fog.Color ?? frame.SkyPose?.HorizonColor ?? frame.BackgroundColor;
        FogColor = frame.HasBrightLight ? ColorScale.ToLinear(color) : new Vector3(color.Red, color.Green, color.Blue);
        FogTop = fog.Top;
        FogFadeHeight = fog.FadeHeight;
        FogHalvings = 1f / fog.HalfDistance;
        FogStrength = fog.Strength;
        FogLumps = fog.Lumps;
        FogOffset = fog.Offset;
        LumpsPerUnit = 1f / fog.LumpSize;
    }

    private void AddBeams(in SunbeamsPose beams, in LightUniforms light)
    {
        WorldToShadow = light.WorldToShadow;
        TowardLight = light.TowardLight;
        BeamLight = light.DirectLight * beams.Strength;
        BeamReach = beams.Reach;
        BeamTowardLight = beams.TowardLight;
        BeamDust = beams.Dust;
        DustSeconds = beams.Seconds;
    }
}
