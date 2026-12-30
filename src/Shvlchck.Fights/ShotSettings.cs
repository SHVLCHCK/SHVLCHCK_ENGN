// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Fights;

/// <summary>One kind of shot, for data files: something small that flies by itself and hits the first one in its way.</summary>
public sealed record ShotSettings
{
    /// <summary>Gets how fast it flies.</summary>
    [DataValue("How fast it flies, in tiles per second.", Minimum = 0.1, Maximum = 200)]
    public required float TilesPerSecond { get; init; }

    /// <summary>Gets how far it flies.</summary>
    [DataValue("How far it flies when nothing is in the way, in tiles.", Minimum = 0.1, Maximum = FightArea.MostTiles)]
    public required float Tiles { get; init; }

    /// <summary>Gets how wide it is.</summary>
    [DataValue(
        "How wide it is, in tiles. It is round. A wall stops its middle, so a wide one can get past a corner that its edge touches.",
        Minimum = 0.05,
        Maximum = 20)]
    public required float Size { get; init; }

    /// <summary>Gets how much health a hit takes.</summary>
    [DataValue("How much health a hit takes. 0 only pushes.", Minimum = 0, Maximum = 1000000)]
    public required int Damage { get; init; }

    /// <summary>Gets how far a hit pushes, or null for not at all.</summary>
    [DataValue("How far a hit pushes somebody, in the direction in which it flies. Leave it out for not at all.")]
    public FightPush? Push { get; init; }

    /// <summary>Gets how long a hit dazes, or null for as long as the one who is hit says.</summary>
    [DataValue(
        "How long a hit dazes somebody, in seconds. Leave it out for the 'dazedSeconds' of the one who is hit.",
        Minimum = 0,
        Maximum = MovePart.MostSeconds)]
    public float? DazedSeconds { get; init; }

    /// <summary>Gets whether it also hits those of the own side, or null for no.</summary>
    [DataValue("Whether it also hits those who are on the side of the one who shot. Leave it out for no.")]
    public bool? HitsOwnSide { get; init; }

    /// <summary>Gets whether a strike of the other side sweeps it away, or null for no.</summary>
    [DataValue("Whether a 'strike' of the other side sweeps it away, such as a swing of the hero. Leave it out for no.")]
    public bool? CanBeSweptAway { get; init; }

    /// <summary>Gets how fast it turns toward somebody, or null when it flies straight.</summary>
    [DataValue(
        "How many degrees it turns in one second toward the one who was nearest when it was sent off. About 60 can still be avoided. Leave "
            + "it out for a shot that flies straight.",
        Minimum = 1,
        Maximum = 3600)]
    public float? TurnsDegreesPerSecond { get; init; }

    /// <summary>Gets the cloud that it leaves where it ends, or null for none.</summary>
    [DataValue("The cloud that it leaves where it hits or ends, which is one of the 'clouds' of this file. Leave it out for none.")]
    public string? Leaves { get; init; }

    internal Blow Blow => new(Area: null, 0f, Damage, Push, DazedSeconds, FreezeSeconds: 0f, HitsOwnSide == true);
}
