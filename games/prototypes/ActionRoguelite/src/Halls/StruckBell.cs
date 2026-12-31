// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;

namespace Shvlchck.Games.ActionRoguelite.Halls;

/// <summary>How a bell works that dazes somebody.</summary>
internal sealed record StruckBellSettings
{
    [DataValue("How near he has to be when she strikes it, in tiles from the bell to his middle.", Minimum = 0.5, Maximum = 20)]
    public required float NearTiles { get; init; }

    [DataValue("How wide the bell is, in tiles. A blow has to reach its edge.", Minimum = 0.1, Maximum = 4)]
    public required float TilesWide { get; init; }

    [DataValue(
        "How long after it dazed him the bell cannot do it again, in seconds. When he is not near, striking it costs nothing.", Minimum = 0, Maximum = 120)]
    public required float SecondsBetween { get; init; }

    [DataValue("The move that he begins then, which has a 'rest' with 'isOpen'.")]
    public required string Begins { get; init; }
}

/// <summary>A bell that can be struck. It hangs high enough to walk under it.</summary>
/// <param name="place">Its place on the ground.</param>
/// <param name="settings">How it works.</param>
/// <param name="secondsPerStep">How long one step is.</param>
internal sealed class StruckBell(Vector2 place, StruckBellSettings settings, float secondsPerStep)
{
    /// <summary>A blow counts a little beside its slice, because the bell is round.</summary>
    private const float DegreesBeside = 20f;

    public Vector2 Place { get; } = place;

    /// <summary>How long ago it was struck, or infinite when that never happened.</summary>
    public float SecondsSinceStruck { get; private set; } = float.PositiveInfinity;

    /// <summary>How long it takes until it can daze somebody again.</summary>
    public float SecondsUntilReady { get; private set; }

    public bool IsReady => SecondsUntilReady <= 0f;

    /// <summary>Whether it was struck in this step.</summary>
    public bool WasStruck { get; private set; }

    /// <summary>Whether that dazed somebody.</summary>
    public bool HasDazed { get; private set; }

    /// <summary>How much of the pause is over, from 0 to 1.</summary>
    public float ReadyShare => settings.SecondsBetween <= 0f ? 1f : 1f - Math.Clamp(SecondsUntilReady / settings.SecondsBetween, 0f, 1f);

    /// <summary>Lets time go on. Call it at the beginning of each step.</summary>
    public void Step()
    {
        WasStruck = false;
        HasDazed = false;
        SecondsSinceStruck += secondsPerStep;
        SecondsUntilReady = MathF.Max(SecondsUntilReady - secondsPerStep, 0f);
    }

    public bool IsNear(Fighter fighter)
    {
        return Vector2.Distance(fighter.Middle, Place) <= settings.NearTiles;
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
