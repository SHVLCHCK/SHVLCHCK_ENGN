// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What falls around the camera, for Falling.vert.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct FallingUniforms
{
    /// <summary>The middle of the boxes is this part of their width in front of the viewer, where more of what falls is seen.</summary>
    private const float PartInFront = 0.3f;

    public WeatherUniforms Weather;
    public Vector3 Eye;

    /// <summary>How much of the world one pixel covers, for each unit of the distance.</summary>
    public float PixelSize;
    public Vector3 Right;
    public float Kind;
    public Vector3 Up;
    public float Radius;

    /// <summary>Straight ahead, times how far the middle of a box is there as a part of its width.</summary>
    public Vector3 ToMiddle;
    public float Sway;
    public Vector3 Velocity;
    public float Glow;

    /// <summary>On the linear scale.</summary>
    public Vector3 Color;
    public float Alpha;
    public float Chance;
    public float HasLight;
    public float IsBright;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public float Unused;
    public FallingBoxes Boxes;

    /// <param name="weather">The weather.</param>
    /// <param name="uniforms">The same for the shader.</param>
    /// <param name="view">What the materials know about the viewer.</param>
    /// <param name="hasLight">Whether the frame has a light.</param>
    /// <param name="isBright">Whether light can be brighter than white.</param>
    public static FallingUniforms From(
        in WeatherPose weather, in WeatherUniforms uniforms, in MaterialViewUniforms view, bool hasLight, bool isBright)
    {
        FallingUniforms result = new()
        {
            Weather = uniforms,
            Eye = view.Viewer,
            PixelSize = 2f * view.ToTopEdge.Length() / (view.Forward.Length() * view.PictureHeight),
            Right = Vector3.Normalize(view.ToRightEdge),
            Kind = (float)weather.Kind,
            Up = Vector3.Normalize(view.ToTopEdge),
            Radius = weather.Radius,
            ToMiddle = Vector3.Normalize(view.Forward) * PartInFront,
            Sway = weather.Sway,
            Velocity = weather.Velocity,
            Glow = weather.Glow,
            Color = ColorScale.ToLinear(weather.Color),
            Alpha = weather.Color.Alpha,
            Chance = weather.Chance & 0xFFFF,
            HasLight = hasLight ? 1f : 0f,
            IsBright = isBright ? 1f : 0f,
        };

        for (int index = 0; index < WeatherPose.BoxCount; index++)
        {
            result.Boxes[index] = weather.GetBox(index);
        }

        return result;
    }
}

/// <summary>One of the boxes in which something falls.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct FallingBox
{
    /// <summary>How far everything in it has moved, from 0 to 1 for the whole box.</summary>
    public Vector3 Moved;
    public float Width;
    public float Height;

    /// <summary>How fast everything in it falls, as a factor.</summary>
    public float Speed;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector2 Unused;
}

/// <summary>All boxes.</summary>
[InlineArray(WeatherPose.BoxCount)]
internal struct FallingBoxes
{
    private FallingBox first;
}
