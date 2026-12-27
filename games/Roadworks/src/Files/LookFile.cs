// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>The contents of <c>look.json</c>: all colors, the light and the shapes of the car.</summary>
internal sealed record LookFile
{
    public const string FileName = "look.json";

    public static DataFormat<LookFile> Format { get; } = new(
        "look", version: 1, "The colors, the light and the shapes of the car.", RoadworksJson.Default.LookFile);

    [DataValue("The color behind everything.")]
    public required Color Background { get; init; }

    [DataValue("The color of the light squares of the ground.")]
    public required Color LightGround { get; init; }

    [DataValue("The color of the dark squares of the ground.")]
    public required Color DarkGround { get; init; }

    [DataValue("The color of the light squares of rough ground.")]
    public required Color LightRoughGround { get; init; }

    [DataValue("The color of the dark squares of rough ground.")]
    public required Color DarkRoughGround { get; init; }

    [DataValue("The color of the walls and the fence.")]
    public required Color Walls { get; init; }

    [DataValue("The color of the light squares of the start line.")]
    public required Color StartLineLight { get; init; }

    [DataValue("The color of its dark squares.")]
    public required Color StartLineDark { get; init; }

    [DataValue("The light on everything.")]
    public required LightLook Light { get; init; }

    [DataValue("The boxes that the car is made of. They only change the picture, not what the car touches.")]
    public required IReadOnlyList<CarBox> CarBoxes { get; init; }

    [DataValue("The wheels.")]
    public required WheelLook Wheels { get; init; }
}

/// <summary>A light that shines from one direction, like the sun, and a softer one from everywhere.</summary>
internal sealed record LightLook
{
    [DataValue("How far the light is to the right. Below 0, it comes from the left.", Minimum = -100, Maximum = 100)]
    public required float Right { get; init; }

    [DataValue("How far the light is up. The higher it is, the shorter the shadows are.", Minimum = 0.1, Maximum = 100)]
    public required float Up { get; init; }

    [DataValue("How far the light is to the near side. Below 0, it comes from the far side.", Minimum = -100, Maximum = 100)]
    public required float Near { get; init; }

    [DataValue("The color of the light.")]
    public required Color Color { get; init; }

    [DataValue("How strong the light is.", Minimum = 0, Maximum = 10)]
    public required float Strength { get; init; }

    [DataValue("The color of the light from everywhere. It is what colors the shadows.")]
    public required Color AmbientColor { get; init; }

    [DataValue("How strong the light from everywhere is. With less of it, the shadows are darker.", Minimum = 0, Maximum = 10)]
    public required float AmbientStrength { get; init; }

    [DataValue("How far from the car shadows are drawn. A smaller distance makes their edges sharper.", Minimum = 1, Maximum = 1000)]
    public required float ShadowDistance { get; init; }
}

/// <summary>A box of the car's picture, measured from the middle of the car's weight.</summary>
internal sealed record CarBox
{
    [DataValue("How far its middle is up. Below 0, it is down.", Minimum = -20, Maximum = 20)]
    public required float Up { get; init; }

    [DataValue("How far its middle is to the back. Below 0, it is to the front.", Minimum = -20, Maximum = 20)]
    public required float Back { get; init; }

    [DataValue("Its width.", Minimum = 0.01, Maximum = 20)]
    public required float Width { get; init; }

    [DataValue("Its height.", Minimum = 0.01, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("Its length.", Minimum = 0.01, Maximum = 20)]
    public required float Length { get; init; }

    [DataValue("Its color. Without one, it has the color of the driver's car.")]
    public Color? Color { get; init; }
}

/// <summary>How the wheels look. Their radius comes from the car.</summary>
internal sealed record WheelLook
{
    [DataValue("How wide a wheel is.", Minimum = 0.01, Maximum = 10)]
    public required float Width { get; init; }

    [DataValue("How round a wheel is: the number of sides around it.", Minimum = 6, Maximum = 128)]
    public required int Sides { get; init; }

    [DataValue("The color of the tires.")]
    public required Color Tire { get; init; }

    [DataValue("The color of every second part of the tires. It makes the rolling visible.")]
    public required Color TireMark { get; init; }

    [DataValue("The color of the sides.")]
    public required Color Hub { get; init; }
}
