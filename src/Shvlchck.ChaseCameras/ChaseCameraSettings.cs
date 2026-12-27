// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.ChaseCameras;

/// <summary>How a <see cref="ChaseCamera"/> follows something, for data files. One unit is one meter.</summary>
public sealed record ChaseCameraSettings
{
    /// <summary>Gets how far the camera is behind.</summary>
    [DataValue("How far the camera is behind.", Minimum = 0.5, Maximum = 1000)]
    public required float Distance { get; init; }

    /// <summary>Gets how much further behind the camera gets for each meter per second.</summary>
    [DataValue("How much further behind the camera gets for each meter per second.", Minimum = 0, Maximum = 10)]
    public required float DistancePerSpeed { get; init; }

    /// <summary>Gets how far the camera is above the place that it looks at.</summary>
    [DataValue("How far the camera is above the place that it looks at.", Minimum = 0, Maximum = 1000)]
    public required float Height { get; init; }

    /// <summary>Gets how far above the middle of the thing the camera looks.</summary>
    [DataValue("How far above the middle of the car the camera looks.", Minimum = -100, Maximum = 100)]
    public required float LookAbove { get; init; }

    /// <summary>Gets the angle between the bottom and the top of the picture, in degrees.</summary>
    [DataValue("The angle between the bottom and the top of the picture. More makes the speed look higher.", Minimum = 10, Maximum = 120)]
    public required float DegreesOfView { get; init; }

    /// <summary>Gets how long the camera needs for most of the way when the thing turns.</summary>
    [DataValue("How long the camera needs for most of the way when the car turns. More shows more of a slide.", Minimum = 0, Maximum = 10)]
    public required float SecondsToTurn { get; init; }

    /// <summary>Gets how long the camera needs for most of the way when the ground gets higher or lower.</summary>
    [DataValue("How long the camera needs for most of the way when the ground gets higher or lower. More keeps bumps out of the picture.", Minimum = 0, Maximum = 10)]
    public required float SecondsToRise { get; init; }

    /// <summary>Gets how much the camera looks where the thing goes in a slide, and not where it points.</summary>
    [DataValue("0 looks where the car points, and 1 looks where it really goes in a slide.", Minimum = 0, Maximum = 1)]
    public required float LookAlongWay { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Distance, 0.5f, 1000f, nameof(Distance));
        NumberCheck.ThrowIfOutside(DistancePerSpeed, 0f, 10f, nameof(DistancePerSpeed));
        NumberCheck.ThrowIfOutside(Height, 0f, 1000f, nameof(Height));
        NumberCheck.ThrowIfOutside(LookAbove, -100f, 100f, nameof(LookAbove));
        NumberCheck.ThrowIfOutside(DegreesOfView, 10f, 120f, nameof(DegreesOfView));
        NumberCheck.ThrowIfOutside(SecondsToTurn, 0f, 10f, nameof(SecondsToTurn));
        NumberCheck.ThrowIfOutside(SecondsToRise, 0f, 10f, nameof(SecondsToRise));
        NumberCheck.ThrowIfOutside(LookAlongWay, 0f, 1f, nameof(LookAlongWay));
    }
}
