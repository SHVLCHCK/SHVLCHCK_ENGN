// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Fights;

/// <summary>What somebody who fights can take, for data files.</summary>
public sealed record FighterSettings
{
    /// <summary>Gets how much health there is at the beginning.</summary>
    [DataValue("How much health there is at the beginning.", Minimum = 1, Maximum = 1000000)]
    public required int Health { get; init; }

    /// <summary>Gets what a hit does.</summary>
    [DataValue("What a hit does, apart from taking health.")]
    public required WhenHit WhenHit { get; init; }

    /// <summary>Gets how long somebody who was beaten stays in the fight.</summary>
    [DataValue(
        "How long somebody who was beaten can still be seen, in seconds, such as for falling over. Nothing can hit them anymore.",
        Minimum = 0,
        Maximum = MovePart.MostSeconds)]
    public required float BeatenSeconds { get; init; }

    /// <summary>Gets how long a press that comes too early still counts, or null for not at all.</summary>
    [DataValue(
        "How long a move that is asked for too early is remembered, in seconds, such as a press shortly before the end of a swing. About 0.2 "
            + "feels right for a player. Leave it out for not at all.",
        Minimum = 0,
        Maximum = 2)]
    public float? RememberSeconds { get; init; }

    /// <summary>Gets whether blows count only during a rest that is open, or null for always.</summary>
    [DataValue(
        "Whether blows count only during a 'rest' with 'isOpen'. At all other times they bounce off. Leave it out when blows always count.")]
    public bool? OnlyHitWhenOpen { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Health);
        ArgumentNullException.ThrowIfNull(WhenHit);
        NumberCheck.ThrowIfBelowZero(WhenHit.DazedSeconds, nameof(WhenHit.DazedSeconds));
        NumberCheck.ThrowIfBelowZero(WhenHit.PushShare ?? 1f, nameof(WhenHit.PushShare));
        NumberCheck.ThrowIfBelowZero(WhenHit.SafeSeconds ?? 0f, nameof(WhenHit.SafeSeconds));
        NumberCheck.ThrowIfBelowZero(BeatenSeconds, nameof(BeatenSeconds));
        NumberCheck.ThrowIfBelowZero(RememberSeconds ?? 0f, nameof(RememberSeconds));
    }
}

/// <summary>What a hit does to somebody, apart from taking health.</summary>
public sealed record WhenHit
{
    /// <summary>Gets how long somebody can do nothing after a hit.</summary>
    [DataValue("How long somebody can do nothing after a hit, in seconds.", Minimum = 0, Maximum = MovePart.MostSeconds)]
    public required float DazedSeconds { get; init; }

    /// <summary>Gets whether a hit stops a move.</summary>
    [DataValue("Whether a hit stops the move of this fighter. If not, a hit during a move only takes health: no push and no daze.")]
    public required bool StopsMove { get; init; }

    /// <summary>Gets how much of a push counts, or null for all of it.</summary>
    [DataValue("How much of a push counts. 1 is all of it, and somebody heavy has less. Leave it out for 1.", Minimum = 0, Maximum = 10)]
    public float? PushShare { get; init; }

    /// <summary>Gets how long nothing can hit again, or null for not at all.</summary>
    [DataValue(
        "How long nothing can hit again after a hit, in seconds. It counts from the hit, so it must be longer than 'dazedSeconds' to help. "
            + "Leave it out for not at all.",
        Minimum = 0,
        Maximum = MovePart.MostSeconds)]
    public float? SafeSeconds { get; init; }
}
