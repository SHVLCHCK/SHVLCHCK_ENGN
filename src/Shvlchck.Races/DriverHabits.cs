// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Races;

/// <summary>What all computer drivers have in common, for data files. It is a part of <see cref="RaceSettings"/>. One unit is one meter.</summary>
public sealed record DriverHabits
{
    /// <summary>Gets how far ahead a driver looks when the car stands.</summary>
    [DataValue("How far ahead a driver looks when the car stands. The car steers toward that place.", Minimum = 1, Maximum = 100)]
    public required float LookAhead { get; init; }

    /// <summary>Gets how much farther a driver looks for each meter per second.</summary>
    [DataValue("How much farther ahead a driver looks for each meter per second. More is calmer, and cuts corners.", Minimum = 0, Maximum = 5)]
    public required float LookAheadSeconds { get; init; }

    /// <summary>Gets how strongly a driver steers.</summary>
    [DataValue("How strongly a driver steers toward the place ahead.", Minimum = 0.1, Maximum = 20)]
    public required float SteeringStrength { get; init; }

    /// <summary>Gets how far a driver stays from the edge of the road.</summary>
    [DataValue("How far the middle of the car stays from the edge of the road.", Minimum = 0, Maximum = 30)]
    public required float RoadMargin { get; init; }

    /// <summary>Gets how far apart the middles of two cars must be to drive beside each other.</summary>
    [DataValue("How far to the side the middle of another car must be, so that there is room to pass it.", Minimum = 0.5, Maximum = 30)]
    public required float SideGap { get; init; }

    /// <summary>Gets how far a driver stays behind a car that cannot be passed.</summary>
    [DataValue("How far a driver stays behind a car that cannot be passed now, from middle to middle.", Minimum = 1, Maximum = 100)]
    public required float FollowGap { get; init; }

    /// <summary>Gets how long before reaching a slower car a driver goes to another side.</summary>
    [DataValue("How many seconds before it reaches a slower car a driver begins to go to another side.", Minimum = 0.1, Maximum = 30)]
    public required float AvoidSeconds { get; init; }

    /// <summary>Gets how fast a driver goes to another side.</summary>
    [DataValue("How fast a driver goes to another side, in meters per second.", Minimum = 0.1, Maximum = 50)]
    public required float SideSpeed { get; init; }

    /// <summary>Gets how long a car stands before its driver backs up.</summary>
    [DataValue("How many seconds a car stands at an obstacle before its driver backs up.", Minimum = 0.1, Maximum = 30)]
    public required float StuckSeconds { get; init; }

    /// <summary>Gets how long a driver backs up.</summary>
    [DataValue("How many seconds a driver backs up.", Minimum = 0.1, Maximum = 30)]
    public required float BackSeconds { get; init; }

    /// <summary>Gets how long a driver tries to get on before the car is put back.</summary>
    [DataValue("How many seconds a driver can go without getting ahead. Then the car is put back on the road.", Minimum = 1, Maximum = 120)]
    public required float GiveUpSeconds { get; init; }

    /// <summary>Gets how fast a driver goes after the finish.</summary>
    [DataValue("How fast a driver goes after the finish, as a part of the usual speed.", Minimum = 0.1, Maximum = 1)]
    public required float SpeedAfterFinish { get; init; }

    /// <summary>A file was checked by its schema already, but habits can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(LookAhead, 1f, 100f, nameof(LookAhead));
        NumberCheck.ThrowIfOutside(LookAheadSeconds, 0f, 5f, nameof(LookAheadSeconds));
        NumberCheck.ThrowIfOutside(SteeringStrength, 0.1f, 20f, nameof(SteeringStrength));
        NumberCheck.ThrowIfOutside(RoadMargin, 0f, 30f, nameof(RoadMargin));
        NumberCheck.ThrowIfOutside(SideGap, 0.5f, 30f, nameof(SideGap));
        NumberCheck.ThrowIfOutside(FollowGap, 1f, 100f, nameof(FollowGap));
        NumberCheck.ThrowIfOutside(AvoidSeconds, 0.1f, 30f, nameof(AvoidSeconds));
        NumberCheck.ThrowIfOutside(SideSpeed, 0.1f, 50f, nameof(SideSpeed));
        NumberCheck.ThrowIfOutside(StuckSeconds, 0.1f, 30f, nameof(StuckSeconds));
        NumberCheck.ThrowIfOutside(BackSeconds, 0.1f, 30f, nameof(BackSeconds));
        NumberCheck.ThrowIfOutside(GiveUpSeconds, 1f, 120f, nameof(GiveUpSeconds));
        NumberCheck.ThrowIfOutside(SpeedAfterFinish, 0.1f, 1f, nameof(SpeedAfterFinish));
    }
}
