// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>A wind at one moment. <see cref="WindUniforms"/> is what the shaders get of it.</summary>
/// <param name="Uniforms">What the shaders know.</param>
/// <param name="Carried">How far the wind has carried what flies in it.</param>
/// <param name="Way">How far it has blown, whatever the direction was.</param>
internal readonly record struct WindPose(WindUniforms Uniforms, Vector2 Carried, double Way)
{
    public static WindPose From(in WindState state, float gustSize)
    {
        double gustsPerUnit = 1.0 / gustSize;

        return new WindPose(
            new WindUniforms
            {
                Velocity = state.Velocity,
                CarriedGusts = new Vector2(
                    (float)Wrap(state.CarriedX * gustsPerUnit, Wind.GustsInRound), (float)Wrap(state.CarriedZ * gustsPerUnit, Wind.GustsInRound)),
                GustsPerUnit = (float)gustsPerUnit,
                GustStrength = state.Gusts,
                Flutter = (float)Wrap(state.Flutter, Math.Tau),
                IsThere = 1f,
            },
            new Vector2((float)state.CarriedX, (float)state.CarriedZ),
            state.Way);
    }

    /// <summary>Does the same as FindWindSpeed in Wind.hlsli.</summary>
    /// <param name="place">The X and Z of the place.</param>
    public float FindSpeed(Vector2 place)
    {
        float gust = FindGust((place * Uniforms.GustsPerUnit) - Uniforms.CarriedGusts);
        return Uniforms.Velocity.Length() * float.Lerp(1f, 0.1f + (1.8f * gust), Uniforms.GustStrength);
    }

    /// <summary>Gives how strong a gust is, from 0 to 1, for a place that is counted in gusts.</summary>
    private static float FindGust(Vector2 place)
    {
        float lumps = (FindLumps(place, 1) * 0.7f) + (FindLumps(place * 2f, 2) * 0.3f);
        return SteadyNoise.Soften(Math.Clamp((lumps - 0.22f) / 0.56f, 0f, 1f));
    }

    private static float FindLumps(Vector2 place, uint row)
    {
        float cellX = MathF.Floor(place.X);
        float cellY = MathF.Floor(place.Y);
        float shareX = SteadyNoise.Soften(place.X - cellX);
        float shareY = SteadyNoise.Soften(place.Y - cellY);
        int x = (int)cellX;
        int y = (int)cellY;
        float below = float.Lerp(FindChance(x, y, row), FindChance(x + 1, y, row), shareX);
        float above = float.Lerp(FindChance(x, y + 1, row), FindChance(x + 1, y + 1, row), shareX);
        return float.Lerp(below, above, shareY);
    }

    /// <summary>Whole numbers are the same on every graphics card, so this is exactly what the shader finds.</summary>
    private static float FindChance(int x, int y, uint row)
    {
        uint number = ((uint)(x & (Wind.GustsInRound - 1)) * 374761393u) + ((uint)(y & (Wind.GustsInRound - 1)) * 668265263u) + (row * 2246822519u);
        number = (number ^ (number >> 13)) * 1274126177u;
        number = (number ^ (number >> 15)) * 2246822519u;
        return ((number ^ (number >> 16)) & 0xFFFFFF) / 16777215f;
    }

    private static double Wrap(double value, double round)
    {
        return value - (Math.Floor(value / round) * round);
    }
}

/// <summary>A wind for Wind.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct WindUniforms
{
    /// <summary>How fast it blows on average along X and Z, in units for each second.</summary>
    public Vector2 Velocity;

    /// <summary>How far the gusts have travelled, counted in gusts.</summary>
    public Vector2 CarriedGusts;
    public float GustsPerUnit;
    public float GustStrength;

    /// <summary>How far things have gone to and fro, in radians from 0 to a whole turn. Only whole multiples of it go on without a jump.</summary>
    public float Flutter;

    /// <summary>1 for a wind, and 0 when the game gave none.</summary>
    public float IsThere;
}
