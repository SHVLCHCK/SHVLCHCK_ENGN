// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Fights;

/// <summary>
/// One kind of cloud, for data files: a round place that hurts for a while, such as stink, fire or a puddle. It first grows, which is its
/// warning.
/// </summary>
public sealed record CloudSettings
{
    internal const int UsuallyMostAtOnce = 50;
    internal const float UsualSecondsBetweenHits = 1f;

    /// <summary>Gets how far it reaches from its middle.</summary>
    [DataValue("How far it reaches from its middle when it has grown, in tiles.", Minimum = 0.05, Maximum = FightArea.MostTiles)]
    public required float Tiles { get; init; }

    /// <summary>Gets how long it grows.</summary>
    [DataValue("How long it grows, in seconds. Until then it hurts nobody, so this is the time to get away.", Minimum = 0, Maximum = MovePart.MostSeconds)]
    public required float SecondsToGrow { get; init; }

    /// <summary>Gets how long it hurts.</summary>
    [DataValue("How long it hurts after it has grown, in seconds. Then it is gone.", Minimum = 0, Maximum = 3600)]
    public required float Seconds { get; init; }

    /// <summary>Gets how many of them there are at most, or null for 50.</summary>
    [DataValue(
        "How many of this kind there are at most in the whole fight. When one more comes, the oldest goes. So no fight loses all of its "
            + "ground. Leave it out for 50.",
        Minimum = 1,
        Maximum = 1000)]
    public int? MostAtOnce { get; init; }

    /// <summary>Gets how much health it takes.</summary>
    [DataValue("How much health it takes each time. 0 only pushes.", Minimum = 0, Maximum = 1000000)]
    public required int Damage { get; init; }

    /// <summary>Gets how long it takes until it hurts the same one again, or null for one second.</summary>
    [DataValue("How long it takes until it hurts the same one again, in seconds. Leave it out for 1.", Minimum = 0.05, Maximum = 3600)]
    public float? SecondsBetweenHits { get; init; }

    /// <summary>Gets how far a hit pushes, or null for not at all.</summary>
    [DataValue("How far a hit pushes somebody out of it. Leave it out for not at all.")]
    public FightPush? Push { get; init; }

    /// <summary>Gets how long a hit dazes, or null for as long as the one who is hit says.</summary>
    [DataValue(
        "How long a hit dazes somebody, in seconds. Leave it out for the 'dazedSeconds' of the one who is hit.",
        Minimum = 0,
        Maximum = MovePart.MostSeconds)]
    public float? DazedSeconds { get; init; }

    /// <summary>Gets whether it also hits those of the own side, or null for no.</summary>
    [DataValue("Whether it also hurts those who are on the side of the one who left it. Leave it out for no.")]
    public bool? HitsOwnSide { get; init; }

    internal Blow Blow => new(Area: null, 0f, Damage, Push, DazedSeconds, FreezeSeconds: 0f, HitsOwnSide == true);
}
