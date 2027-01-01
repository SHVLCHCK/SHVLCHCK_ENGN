// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;

namespace Shvlchck.Traps;

/// <summary>How a bell works that dazes somebody. Use it as the type of a property in a data file.</summary>
public sealed record StruckBellSettings
{
    /// <summary>Gets how near somebody has to be, in tiles from the bell to their middle.</summary>
    [DataValue("How near somebody has to be when it is struck, in tiles from the bell to their middle.", Minimum = 0.5, Maximum = 20)]
    public required float NearTiles { get; init; }

    /// <summary>Gets how wide the bell is, in tiles.</summary>
    [DataValue("How wide the bell is, in tiles. A blow has to reach its edge.", Minimum = 0.1, Maximum = 4)]
    public required float TilesWide { get; init; }

    /// <summary>Gets how long the bell cannot daze anybody after it did, in seconds.</summary>
    [DataValue(
        "How long after it dazed somebody the bell cannot do it again, in seconds. When nobody is near, striking it costs nothing.", Minimum = 0, Maximum = 120)]
    public required float SecondsBetween { get; init; }

    /// <summary>Gets the move that begins when somebody is dazed.</summary>
    [DataValue("The move that begins then for whoever is dazed, such as one with a 'rest' that has 'isOpen'.")]
    public required string Begins { get; init; }
}

/// <summary>A bell that dazes somebody who is near when it is struck, such as a boss. It hangs high enough to walk under it.</summary>
/// <example>
/// <code>
/// // At the beginning of each step:
/// bell.Step();
/// // When a strike of the hero begins:
/// bell.Strike(area, boss.Fighter);
/// </code>
/// </example>
/// <param name="place">Its place on the ground.</param>
/// <param name="settings">How it works.</param>
/// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
public sealed class StruckBell(Vector2 place, StruckBellSettings settings, int stepsPerSecond)
{
    /// <summary>A blow counts a little beside its slice, because the bell is round.</summary>
    private const float DegreesBeside = 20f;

    private readonly float secondsPerStep = 1f / stepsPerSecond;

    /// <summary>Gets its place on the ground, in tiles.</summary>
    public Vector2 Place { get; } = place;

    /// <summary>Gets how long ago it was struck, in seconds, or infinite when that never happened.</summary>
    public float SecondsSinceStruck { get; private set; } = float.PositiveInfinity;

    /// <summary>Gets how many seconds it takes until it can daze somebody again.</summary>
    public float SecondsUntilReady { get; private set; }

    /// <summary>Gets whether it can daze somebody now.</summary>
    public bool IsReady => SecondsUntilReady <= 0f;

    /// <summary>Gets whether it was struck in this step.</summary>
    public bool WasStruck { get; private set; }

    /// <summary>Gets whether that dazed somebody.</summary>
    public bool HasDazed { get; private set; }

    /// <summary>Gets how much of the pause is over, from 0 to 1.</summary>
    public float ReadyShare => settings.SecondsBetween <= 0f ? 1f : 1f - Math.Clamp(SecondsUntilReady / settings.SecondsBetween, 0f, 1f);

    /// <summary>Lets time go on. Call it at the beginning of each step.</summary>
    public void Step()
    {
        WasStruck = false;
        HasDazed = false;
        SecondsSinceStruck += secondsPerStep;
        SecondsUntilReady = MathF.Max(SecondsUntilReady - secondsPerStep, 0f);
    }

    /// <summary>Says whether somebody is near enough to be dazed.</summary>
    /// <param name="fighter">Who it is.</param>
    /// <returns>Whether they are.</returns>
    public bool IsNear(Fighter fighter)
    {
        ArgumentNullException.ThrowIfNull(fighter);
        return Vector2.Distance(fighter.Center, Place) <= settings.NearTiles;
    }

    /// <summary>Lets a blow count when it reaches the bell.</summary>
    /// <param name="area">The area of the blow, which is a circle or a slice.</param>
    /// <param name="target">Whom the bell dazes when he is near, or null when there is nobody.</param>
    public void Strike(in HitArea area, Fighter? target)
    {
        if (!IsReachedBy(area))
        {
            return;
        }

        WasStruck = true;
        SecondsSinceStruck = 0f;

        if (IsReady && target is { IsBeaten: false, IsHidden: false } && target.Move != settings.Begins && IsNear(target))
        {
            HasDazed = true;
            SecondsUntilReady = settings.SecondsBetween;
            target.Interrupt(settings.Begins);
        }
    }

    private bool IsReachedBy(in HitArea area)
    {
        Vector2 way = Place - area.Place;
        float distance = way.Length();
        float halfWidth = settings.TilesWide / 2f;

        if (distance <= halfWidth)
        {
            return true;
        }

        float mostDegrees = MathF.Min((area.Degrees / 2f) + DegreesBeside, 180f);
        return distance - halfWidth <= area.Tiles && Vector2.Dot(way / distance, area.Direction) >= MathF.Cos(float.DegreesToRadians(mostDegrees)) - 0.001f;
    }
}
