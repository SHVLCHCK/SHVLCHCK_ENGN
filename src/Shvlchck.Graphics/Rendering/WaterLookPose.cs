// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What the look of a water was when the game gave it to the frame.</summary>
internal readonly struct WaterLookPose
{
    /// <summary>Darker than this, water has no color of its own and takes the same of all light. It also prevents a division by 0.</summary>
    private const float LeastColor = 0.0001f;

    /// <summary>How much more the water takes from the color that it has least of.</summary>
    private const float MostDifference = 2f;

    public WaterLookPose(WaterLook look)
    {
        DeepLight = ColorScale.ToLinear(look.DeepColor);
        Halvings = FindHalvings(DeepLight, look.ClearDistance);
        Mirror = look.Mirror;
        MirrorSize = look.MirrorSize;
        RippleStrength = look.RippleStrength;
        RippleSize = look.RippleSize;
        RippleSpeed = look.RippleSpeed;
        Gusts = look.Gusts;
        GustSize = look.GustSize;
        Bending = look.Bending;
        Glitter = look.Glitter;
        ShoreDepth = look.ShoreDepth;
        LightPatterns = look.LightPatterns;
        Foam = look.Foam;
        FoamLight = ColorScale.ToLinear(look.FoamColor);
        CrestLight = ColorScale.ToLinear(look.CrestColor);
    }

    /// <summary>The color of deep water, on the linear scale.</summary>
    public Vector3 DeepLight { get; }

    /// <summary>How often each unit of the way through the water halves the red, green and blue.</summary>
    public Vector3 Halvings { get; }

    public float Mirror { get; }

    public float MirrorSize { get; }

    public float RippleStrength { get; }

    public float RippleSize { get; }

    public float RippleSpeed { get; }

    public float Gusts { get; }

    public float GustSize { get; }

    public float Bending { get; }

    public float Glitter { get; }

    public float ShoreDepth { get; }

    public float LightPatterns { get; }

    public float Foam { get; }

    /// <summary>The color of foam, on the linear scale.</summary>
    public Vector3 FoamLight { get; }

    /// <summary>The color of the light that comes through a wave, on the linear scale.</summary>
    public Vector3 CrestLight { get; }

    /// <summary>
    /// Water has the color of the light that it does not take away. So what is missing in deep water is what goes first, and the three
    /// together lose half of their light on the clear distance.
    /// </summary>
    private static Vector3 FindHalvings(Vector3 deepLight, float clearDistance)
    {
        float strongest = MathF.Max(deepLight.X, MathF.Max(deepLight.Y, deepLight.Z));
        Vector3 missing = strongest > LeastColor ? Vector3.One - (deepLight / strongest) : Vector3.Zero;
        Vector3 speeds = Vector3.One + (missing * MostDifference);
        return speeds * (3f / (speeds.X + speeds.Y + speeds.Z) / clearDistance);
    }
}
