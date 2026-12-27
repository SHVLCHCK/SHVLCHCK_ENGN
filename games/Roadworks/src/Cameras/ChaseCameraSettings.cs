// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Roadworks.Cameras;

/// <summary>How a <see cref="ChaseCamera"/> follows something that drives.</summary>
internal sealed record ChaseCameraSettings
{
    [DataValue("How far the camera is behind.", Minimum = 0.5, Maximum = 1000)]
    public required float Distance { get; init; }

    [DataValue("How much further behind the camera gets for each meter per second.", Minimum = 0, Maximum = 10)]
    public required float DistancePerSpeed { get; init; }

    [DataValue("How far the camera is above the place that it looks at.", Minimum = 0, Maximum = 1000)]
    public required float Height { get; init; }

    [DataValue("How far above the middle of the car the camera looks.", Minimum = -100, Maximum = 100)]
    public required float LookAbove { get; init; }

    [DataValue("The angle between the bottom and the top of the picture. More makes the speed look higher.", Minimum = 10, Maximum = 120)]
    public required float DegreesOfView { get; init; }

    [DataValue("How long the camera needs for most of the way when the car turns. More shows more of a slide.", Minimum = 0, Maximum = 10)]
    public required float SecondsToTurn { get; init; }

    [DataValue("How long the camera needs for most of the way when the ground gets higher or lower. More keeps bumps out of the picture.", Minimum = 0, Maximum = 10)]
    public required float SecondsToRise { get; init; }

    [DataValue("0 looks where the car points, and 1 looks where it really goes in a slide.", Minimum = 0, Maximum = 1)]
    public required float LookAlongWay { get; init; }
}
