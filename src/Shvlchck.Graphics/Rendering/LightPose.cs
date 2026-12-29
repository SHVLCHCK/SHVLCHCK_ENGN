// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a light was like when the game gave it to the frame.</summary>
internal readonly struct LightPose
{
    public LightPose(Light light)
    {
        Direction = light.Direction;
        DirectColor = ColorScale.ToLinear(light.Color);
        DirectLight = DirectColor * light.Strength;
        AmbientLight = ColorScale.ToLinear(light.AmbientColor) * light.AmbientStrength;
        HasShadows = light.HasShadows;
        ShadowDistance = light.ShadowDistance;
        TurnAxis = light.TurnAxis;
    }

    /// <summary>The way that the light travels, with a length of 1.</summary>
    public Vector3 Direction { get; }

    /// <summary>The color of the light with a direction, on a linear scale and without its strength.</summary>
    public Vector3 DirectColor { get; }

    /// <summary>The red, green and blue of the light with a direction, on a linear scale.</summary>
    public Vector3 DirectLight { get; }

    /// <summary>The red, green and blue of the light from everywhere, on a linear scale.</summary>
    public Vector3 AmbientLight { get; }

    public bool HasShadows { get; }

    /// <summary>The distance that the game chose, or null.</summary>
    public float? ShadowDistance { get; }

    /// <summary>The axis around which the light turns, or null when it has none.</summary>
    public Vector3? TurnAxis { get; }
}
