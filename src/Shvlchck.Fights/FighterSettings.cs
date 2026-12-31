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

    /// <summary>Gets what touching the body does to the other side, or null for nothing.</summary>
    [DataValue("What it does to whoever touches the body, such as that of a beetle. Leave it out when touching hurts nobody.")]
    public FightTouch? Touch { get; init; }

    /// <summary>Gets whether somebody can jump on top of the fighter, or null for no.</summary>
    [DataValue(
        "Whether somebody with 'jumpsOn' can jump on top of it, in a game that is seen from the side. Then the jump counts, and the touch does "
            + "not. Leave it out for no.")]
    public bool? CanBeJumpedOn { get; init; }

    /// <summary>Gets what happens when the fighter jumps on somebody who can be jumped on, or null for nothing.</summary>
    [DataValue(
        "What happens when this fighter falls on top of somebody with 'canBeJumpedOn', in a game that is seen from the side. Leave it out for "
            + "nothing.")]
    public JumpOnTop? JumpsOn { get; init; }

    /// <summary>Whether only a fight that is seen from the side can do what the settings say.</summary>
    internal bool NeedsSideView => CanBeJumpedOn == true || JumpsOn is not null;

    /// <summary>Gets how much health there is in each stage of a boss, or null for somebody without stages. The first one is <see cref="Health"/>.</summary>
    internal IReadOnlyList<int>? HealthOfStages { get; init; }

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
        NumberCheck.ThrowIfBelowZero(JumpsOn?.BounceTilesHigh ?? 0f, nameof(JumpsOn));
    }
}

/// <summary>What touching somebody does, for data files. It comes without a warning, because everybody can see where the body is.</summary>
public sealed record FightTouch
{
    /// <summary>Gets how much health it takes.</summary>
    [DataValue("How much health it takes. 0 only pushes.", Minimum = 0, Maximum = 1000000)]
    public required int Damage { get; init; }

    /// <summary>Gets how far it pushes, or null for not at all.</summary>
    [DataValue("How far it pushes somebody away. Leave it out for not at all.")]
    public FightPush? Push { get; init; }

    /// <summary>Gets how long it dazes, or null for as long as the one who is hit says.</summary>
    [DataValue(
        "How long it dazes somebody, in seconds. Leave it out for the 'dazedSeconds' of the one who is hit.",
        Minimum = 0,
        Maximum = MovePart.MostSeconds)]
    public float? DazedSeconds { get; init; }

    internal Blow Blow => new(Area: null, TilesAroundBody: 0f, Damage, Push, DazedSeconds, FreezeSeconds: 0f, HitsOwnSide: false);
}

/// <summary>What happens when somebody jumps on top of somebody else, for data files.</summary>
public sealed record JumpOnTop
{
    /// <summary>Gets how much health it takes.</summary>
    [DataValue("How much health it takes from the one below.", Minimum = 0, Maximum = 1000000)]
    public required int Damage { get; init; }

    /// <summary>Gets how high the one who jumped bounces.</summary>
    [DataValue(
        "How high the one who jumped bounces, in tiles. The fight says it in 'BounceTilesHigh', and the game does it.",
        Minimum = 0,
        Maximum = 1000)]
    public required float BounceTilesHigh { get; init; }

    internal Blow Blow => new(Area: null, TilesAroundBody: 0f, Damage, Push: null, DazedSeconds: null, FreezeSeconds: 0f, HitsOwnSide: false);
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
