// 270102_code
// 270102_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Where a <see cref="DeepPicture"/> is, for LivingPicture.vert.hlsl, which places both kinds of pictures.</summary>
internal static class DeepPicturePlacement
{
    public static LivingPicturePlacement From(in DeepPicture picture)
    {
        return new LivingPicturePlacement
        {
            Center = new Vector4(picture.Position, 1f),
            Right = new Vector4(picture.Size.X, 0f, 0f, 0f),
            Up = new Vector4(0f, picture.Size.Y, 0f, 0f),
        };
    }
}

/// <summary>What a <see cref="DeepPicture"/> shows in this moment, for DeepPicture.frag.hlsl. The fields are in the same order there.</summary>
/// <remarks>
/// Places go from 0 to 1, right and down. All movement is worked out here, once for each picture, so that the shader has little to do for each pixel.
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct DeepPictureUniforms
{
    private const float FullTurn = MathF.Tau;

    /// <summary>In calm pictures, lights breathe this much slower.</summary>
    private const float CalmSlowness = 2f;

    /// <summary>Fog drifts over numbers by chance that repeat after this many swathes, so that the numbers do not get too large to be exact.</summary>
    private const float FogRound = 4096f;

    /// <summary>The middles of the first and the last pixel of the painting.</summary>
    public Vector4 Inside;

    /// <summary>How far the nearest things are moved, as parts of the painting, the depth that stands still, and how wide the painting is for its height.</summary>
    public Vector4 Shift;

    /// <summary>The depth from which on one sees something, the depth up to which fog lies, how bright lights are, and how strong their halo is.</summary>
    public Vector4 Numbers;

    public Vector4 Tint;

    /// <summary>How far clouds drift in one round, as parts of the painting, how far the round is, and how much they whirl.</summary>
    public Vector4 Clouds;

    /// <summary>How far water falls in one round, how far the round is, how far the streaks came, and how strong they are.</summary>
    public Vector4 Falls;

    public Vector4 FallColor;

    /// <summary>How many fogs, lights and floats there are.</summary>
    public Vector4 Counts;

    /// <summary>The depth, the middle, how far it reaches, and how strong it is.</summary>
    public FogList FogPlaces;

    /// <summary>Red, green, blue, and how many swathes are in the height of the painting.</summary>
    public FogList FogColors;

    /// <summary>How far it drifted, in swathes, and how far it changed its form.</summary>
    public FogList FogMovements;

    /// <summary>The place, and one divided by how far it reaches aside and up.</summary>
    public LightList LightPlaces;

    /// <summary>Red, green, blue, and how strong it is now.</summary>
    public LightList LightColors;

    /// <summary>The cosine and the sine of how it is turned, and how much of it is in the air.</summary>
    public LightList LightTurns;

    /// <summary>The place, the size, and nothing.</summary>
    public FloatList FloatPlaces;

    /// <summary>How far it is from its place now, as parts of the painting.</summary>
    public FloatList FloatWays;

    public static DeepPictureUniforms From(in DeepPicture picture)
    {
        DeepPictureLook look = picture.Look ?? DeepPictureLook.Empty;
        float aspect = picture.Size.X / picture.Size.Y;
        float seconds = picture.Seconds;
        Vector2 halfPixel = new(0.5f / picture.Texture.Width, 0.5f / picture.Texture.Height);
        Vector2 shift = picture.IsCalm ? default : new Vector2(picture.Shift.X / aspect, -picture.Shift.Y);

        DeepPictureUniforms uniforms = new()
        {
            Inside = new Vector4(halfPixel, 1f - halfPixel.X, 1f - halfPixel.Y),
            Shift = new Vector4(shift, look.Still ?? 0f, aspect),
            Numbers = new Vector4(picture.From, picture.To, picture.Brightness, picture.Halo),
            Tint = new Vector4(picture.Tint.Red, picture.Tint.Green, picture.Tint.Blue, picture.Tint.Alpha),
        };
        uniforms.TakeFogs(look.Fogs, picture.IsCalm ? 0f : seconds);
        uniforms.TakeLights(look.Lights, seconds, picture.IsCalm);

        if (!picture.IsCalm)
        {
            uniforms.TakeClouds(look.Clouds, aspect, seconds);
            uniforms.TakeFalls(look.Falls, seconds);
            uniforms.TakeFloats(look.Floats, aspect, seconds);
        }

        return uniforms;
    }

    /// <summary>Gives how strong a light is at a moment.</summary>
    /// <param name="light">The light.</param>
    /// <param name="index">Its number on the picture. Two lights never breathe and flash together.</param>
    /// <param name="seconds">The time.</param>
    /// <param name="isCalm">Whether the player wants calm pictures.</param>
    public static float FindStrength(DeepLight light, int index, float seconds, bool isCalm)
    {
        float length = isCalm ? light.Seconds * CalmSlowness : light.Seconds;
        float breath = 0.5f + (0.5f * MathF.Sin(((seconds / length) + (index * 0.37f)) * FullTurn));
        float strength = float.Lerp(light.Least, light.Most, breath);
        return isCalm || light.Flash is null ? strength : strength + FindFlash(light.Flash, index, seconds);
    }

    /// <summary>A flash comes quickly, trembles once, and goes slowly.</summary>
    private static float FindFlash(DeepFlash flash, int index, float seconds)
    {
        float round = MathF.Floor(seconds / flash.SecondsBetween);
        float room = MathF.Max(flash.SecondsBetween - flash.Seconds, 0f);
        float start = (round * flash.SecondsBetween) + (room * SteadyNoise.FindNumber(index, (long)round));
        float share = (seconds - start) / flash.Seconds;

        if (share is <= 0f or >= 1f)
        {
            return 0f;
        }

        float rise = MathF.Min(share / 0.08f, 1f);
        float tremble = 1f - (0.55f * MathF.Exp(-MathF.Pow((share - 0.22f) / 0.06f, 2f)));
        float fall = (1f - share) * (1f - share);
        return flash.Strength * rise * tremble * fall;
    }

    private static float FindShareOfRound(float seconds, float length)
    {
        float share = seconds / length;
        return share - MathF.Floor(share);
    }

    private void TakeClouds(DeepClouds? clouds, float aspect, float seconds)
    {
        if (clouds is not null)
        {
            Clouds = new Vector4(
                clouds.Aside * clouds.Seconds / aspect, -clouds.Up * clouds.Seconds, FindShareOfRound(seconds, clouds.Seconds), clouds.Whirl);
        }
    }

    private void TakeFalls(DeepFalls? falls, float seconds)
    {
        if (falls is not null)
        {
            // The streaks are the same again after one height of the painting times 64.
            Falls = new Vector4(falls.Speed * falls.Seconds, FindShareOfRound(seconds, falls.Seconds), seconds * falls.Speed % 64f, falls.Strength);
            FallColor = new Vector4(falls.Color.Red, falls.Color.Green, falls.Color.Blue, 0f);
        }
    }

    private void TakeFogs(IReadOnlyList<DeepFog>? fogs, float seconds)
    {
        Counts.X = fogs?.Count ?? 0;

        for (int index = 0; index < (fogs?.Count ?? 0); index++)
        {
            DeepFog fog = fogs![index];
            float drift = seconds * fog.Speed / fog.Size;
            FogPlaces[index] = new Vector4(fog.Depth, fog.Y, fog.Reach, fog.Strength);
            FogColors[index] = new Vector4(fog.Color.Red, fog.Color.Green, fog.Color.Blue, 1f / fog.Size);
            FogMovements[index] = new Vector4(drift % FogRound, seconds * MathF.Abs(fog.Speed) * 0.35f / fog.Size % FogRound, index * 17f, 0f);
        }
    }

    private void TakeLights(IReadOnlyList<DeepLight>? lights, float seconds, bool isCalm)
    {
        Counts.Y = lights?.Count ?? 0;

        for (int index = 0; index < (lights?.Count ?? 0); index++)
        {
            DeepLight light = lights![index];
            (float sine, float cosine) = MathF.SinCos((light.Turn ?? 0f) * MathF.PI / 180f);
            LightPlaces[index] = new Vector4(light.X, light.Y, 1f / light.Width, 1f / light.Height);
            LightColors[index] = new Vector4(light.Color.Red, light.Color.Green, light.Color.Blue, FindStrength(light, index, seconds, isCalm));
            LightTurns[index] = new Vector4(cosine, sine, light.Air ?? 0.15f, 0f);
        }
    }

    private void TakeFloats(IReadOnlyList<DeepFloat>? floats, float aspect, float seconds)
    {
        Counts.Z = floats?.Count ?? 0;

        for (int index = 0; index < (floats?.Count ?? 0); index++)
        {
            DeepFloat thing = floats![index];
            float turn = ((seconds / thing.Seconds) + (index * 0.618f)) * FullTurn;
            FloatPlaces[index] = new Vector4(thing.X, thing.Y, thing.Size, 0f);
            FloatWays[index] = new Vector4(0.35f * thing.Way * MathF.Sin(turn * 0.5f) / aspect, thing.Way * MathF.Sin(turn), 0f, 0f);
        }
    }

    /// <summary>One value for each fog.</summary>
    [InlineArray(DeepPictureLook.MostFogs)]
    internal struct FogList
    {
        private Vector4 first;
    }

    /// <summary>One value for each light.</summary>
    [InlineArray(DeepPictureLook.MostLights)]
    internal struct LightList
    {
        private Vector4 first;
    }

    /// <summary>One value for each thing that floats.</summary>
    [InlineArray(DeepPictureLook.MostFloats)]
    internal struct FloatList
    {
        private Vector4 first;
    }
}
