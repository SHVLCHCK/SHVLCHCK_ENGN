// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Races;

/// <summary>The rules of a race, for data files. It is a part of <see cref="RaceSettings"/>. One unit is one meter.</summary>
public sealed record RaceRules
{
    /// <summary>Gets how many laps the race has.</summary>
    [DataValue("How many laps the race has.", Minimum = 1, Maximum = 1000)]
    public required int Laps { get; init; }

    /// <summary>Gets how long the countdown is.</summary>
    [DataValue("How many seconds the countdown takes.", Minimum = 0, Maximum = 60)]
    public required float CountdownSeconds { get; init; }

    /// <summary>Gets how long the race still goes on after the first car is at the finish, or null until all are.</summary>
    [DataValue(
        "How many seconds the others have after the first car is at the finish. Then the race is over, also for a car that stands still. "
            + "Left out, it goes on until all are at the finish.",
        Minimum = 0,
        Maximum = 3600)]
    public float? SecondsAfterWinner { get; init; }

    /// <summary>Gets the name of the player's car in the order of the race.</summary>
    [DataValue("The name of the player in the order of the race.")]
    public required string PlayerName { get; init; }

    /// <summary>Gets the place of the player at the start, from 1 for the first.</summary>
    [DataValue("The place of the player at the start, where 1 is the first.", Minimum = 1, Maximum = 100)]
    public required int PlayerStartPlace { get; init; }

    /// <summary>Gets how far before the start line the first car stands.</summary>
    [DataValue("How far before the start line the first car stands.", Minimum = 1, Maximum = 100)]
    public required float StartDistance { get; init; }

    /// <summary>Gets how far each car stands behind the one before it.</summary>
    [DataValue("How far each car stands behind the one before it, from middle to middle.", Minimum = 0, Maximum = 100)]
    public required float StartGap { get; init; }

    /// <summary>Gets how far to the side of the middle the cars stand.</summary>
    [DataValue("How far to the side of the middle of the road the cars stand. They take turns, and the first one is on the left.", Minimum = 0, Maximum = 30)]
    public required float StartSide { get; init; }

    /// <summary>Gets how far from every other car one is put back on the road.</summary>
    [DataValue("How far from every other car one is put back on the road. It goes farther back until there is room.", Minimum = 1, Maximum = 100)]
    public required float PutBackGap { get; init; }

    /// <summary>Gets how far below the lowest ground a car has fallen out of the world.</summary>
    [DataValue("How far below the lowest ground a car has fallen out of the world. Then it is put back.", Minimum = 0, Maximum = 1000)]
    public required float FallDepth { get; init; }

    /// <summary>Gets how many small steps the physics makes in each step of the game.</summary>
    [DataValue("How many small steps the physics makes in each step of the game. More keep the springs calmer and take more time.", Minimum = 1, Maximum = 16)]
    public required int SmallSteps { get; init; }

    /// <summary>A file was checked by its schema already, but rules can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Laps, 1f, 1000f, nameof(Laps));
        NumberCheck.ThrowIfOutside(CountdownSeconds, 0f, 60f, nameof(CountdownSeconds));
        NumberCheck.ThrowIfOutside(SecondsAfterWinner ?? 0f, 0f, 3600f, nameof(SecondsAfterWinner));
        NumberCheck.ThrowIfOutside(PlayerStartPlace, 1f, 100f, nameof(PlayerStartPlace));
        NumberCheck.ThrowIfOutside(StartDistance, 1f, 100f, nameof(StartDistance));
        NumberCheck.ThrowIfOutside(StartGap, 0f, 100f, nameof(StartGap));
        NumberCheck.ThrowIfOutside(StartSide, 0f, 30f, nameof(StartSide));
        NumberCheck.ThrowIfOutside(PutBackGap, 1f, 100f, nameof(PutBackGap));
        NumberCheck.ThrowIfOutside(FallDepth, 0f, 1000f, nameof(FallDepth));
        NumberCheck.ThrowIfOutside(SmallSteps, 1f, 16f, nameof(SmallSteps));
    }
}
