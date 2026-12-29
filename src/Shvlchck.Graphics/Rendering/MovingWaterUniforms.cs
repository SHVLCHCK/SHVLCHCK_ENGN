// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What water needs that is more than still, for MovingWater.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MovingWaterUniforms
{
    /// <summary>How long the ripples of a river run along with it before they begin again.</summary>
    private const float FlowCycleSeconds = 0.75f;

    /// <summary>The numbers of the cycles begin again after so many, so that they stay exact. The shader has the same number.</summary>
    private const double MostFlowCycles = 1024.0;

    /// <summary>How many moments of the past, in which foam can have begun, are in the time from one crest to the next.</summary>
    private const float FoamMomentsPerWave = 7f;

    public Vector3 FoamLight;
    public float FoamAmount;
    public Vector3 CrestLight;
    public float LightPatterns;
    public Vector2 SeaMiddle;
    public float SeaHeight;
    public float HighestWave;
    public float WaveCount;
    public float FoamMoment;
    public float IsAboveWaves;
    public float FlowSpeed;
    public float FlowCycles;
    public float CycleSeconds;
    public float FoamTime;
    public float LongestWave;
    public WaveNumbers Waves;
    public WaveNumbers WaveShapes;

    /// <param name="water">The water.</param>
    /// <param name="eye">Where the viewer is.</param>
    public static MovingWaterUniforms From(in WaterInstance water, Vector3 eye)
    {
        MovingWaterUniforms uniforms = new()
        {
            FoamLight = water.Look.FoamLight,
            FoamAmount = water.Look.Foam,
            CrestLight = water.Look.CrestLight,
            LightPatterns = water.Look.LightPatterns,
            FlowSpeed = water.FlowSpeed,
            FlowCycles = (float)(water.Seconds / (double)FlowCycleSeconds % MostFlowCycles),
            CycleSeconds = FlowCycleSeconds,
            FoamTime = water.Seconds * 0.06f,
        };

        if (water.Waves is SeaWaves waves)
        {
            uniforms.UseWaves(waves, water, eye);
        }

        return uniforms;
    }

    private void UseWaves(SeaWaves waves, in WaterInstance water, Vector3 eye)
    {
        ReadOnlySpan<SeaWaves.WaveMotion> motions = waves.Motions;
        Vector2 middle = new(eye.X, eye.Z);
        SeaMiddle = middle;
        SeaHeight = water.Position.Y;
        HighestWave = waves.Highest;
        WaveCount = motions.Length;
        LongestWave = waves.LongestWave;
        IsAboveWaves = eye.Y >= water.Position.Y + waves.FindPoint(middle, water.Seconds).Height ? 1f : 0f;

        for (int index = 0; index < motions.Length; index++)
        {
            ref readonly SeaWaves.WaveMotion motion = ref motions[index];
            Waves[index] = new Vector4(motion.Way * motion.RadiansPerUnit, motion.FindStart(water.Seconds), motion.HalfHeight);
            WaveShapes[index] = new Vector4(motion.Steepness, motion.RadiansPerSecond, MathF.Tau / motion.RadiansPerUnit, 0f);
            FoamMoment = MathF.Max(FoamMoment, MathF.Tau / motion.RadiansPerSecond / FoamMomentsPerWave);
        }
    }

    /// <summary>Four numbers for each wave of a sea.</summary>
    [InlineArray(SeaWaves.MostWaves)]
    internal struct WaveNumbers
    {
        private Vector4 first;
    }
}
