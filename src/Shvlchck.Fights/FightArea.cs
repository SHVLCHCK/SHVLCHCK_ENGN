// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Fights;

/// <summary>The area that an attack hits. It begins at the middle of the attacker's body and points to where the attacker aims.</summary>
/// <remarks>All sizes are in tiles. The shapes are the same as those of the warning areas in the library of effects.</remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "shape")]
[JsonDerivedType(typeof(CircleArea), "circle")]
[JsonDerivedType(typeof(SliceArea), "slice")]
[JsonDerivedType(typeof(StripArea), "strip")]
[JsonDerivedType(typeof(BoxArea), "box")]
[JsonDerivedType(typeof(BodyArea), "body")]
public abstract record FightArea
{
    internal const double MostTiles = 1000;

    private protected FightArea()
    {
    }
}

/// <summary>Everything around the attacker, such as for a stomp.</summary>
public sealed record CircleArea : FightArea
{
    /// <summary>Gets how far it reaches from the middle of the attacker.</summary>
    [DataValue("How far it reaches from the middle of the attacker, in tiles.", Minimum = 0.01, Maximum = MostTiles)]
    public required float Tiles { get; init; }
}

/// <summary>A slice of a circle in front of the attacker, such as for a swing.</summary>
public sealed record SliceArea : FightArea
{
    /// <summary>Gets how far it reaches from the middle of the attacker.</summary>
    [DataValue("How far it reaches from the middle of the attacker, in tiles.", Minimum = 0.01, Maximum = MostTiles)]
    public required float Tiles { get; init; }

    /// <summary>Gets how far it is open. 180 is half a circle.</summary>
    [DataValue("How far the slice is open. 90 is a quarter of a circle, and 180 is half of it.", Minimum = 1, Maximum = 360)]
    public required float Degrees { get; init; }

    /// <summary>Gets how far behind the middle of the attacker its tip is, or null for not at all.</summary>
    [DataValue(
        "How far behind the middle of the attacker the tip of the slice is, in tiles. A little of it hits also those who stand very close "
            + "beside the attacker. Leave it out for 0.",
        Minimum = 0,
        Maximum = MostTiles)]
    public float? TilesBehind { get; init; }
}

/// <summary>A straight strip in front of the attacker, such as for a thrust. It turns with the aim.</summary>
public sealed record StripArea : FightArea
{
    /// <summary>Gets how far it reaches from the middle of the attacker.</summary>
    [DataValue("How far it reaches from the middle of the attacker, in tiles.", Minimum = 0.01, Maximum = MostTiles)]
    public required float Tiles { get; init; }

    /// <summary>Gets how wide it is.</summary>
    [DataValue("How wide the strip is, in tiles.", Minimum = 0.01, Maximum = MostTiles)]
    public required float TilesWide { get; init; }
}

/// <summary>A box to the right or the left of the attacker, for a game that is seen from the side. It never turns.</summary>
public sealed record BoxArea : FightArea
{
    /// <summary>Gets how far it reaches from the middle of the attacker.</summary>
    [DataValue("How far it reaches from the middle of the attacker to the side, in tiles.", Minimum = 0.01, Maximum = MostTiles)]
    public required float Tiles { get; init; }

    /// <summary>Gets how high it is.</summary>
    [DataValue("How high the box is, in tiles.", Minimum = 0.01, Maximum = MostTiles)]
    public required float TilesHigh { get; init; }

    /// <summary>Gets how far above the feet of the attacker it begins, or null for at the feet.</summary>
    [DataValue(
        "How far above the feet of the attacker the box begins, in tiles. Below 0 it reaches under the feet. Leave it out for 0.",
        Minimum = -MostTiles,
        Maximum = MostTiles)]
    public float? TilesUp { get; init; }
}

/// <summary>The body of the attacker, such as for somebody who runs into others.</summary>
public sealed record BodyArea : FightArea
{
    /// <summary>Gets how far it reaches beyond the body on each side, or null for not at all.</summary>
    [DataValue("How far it reaches beyond the body on each side, in tiles. Leave it out for 0.", Minimum = 0, Maximum = MostTiles)]
    public float? TilesAround { get; init; }
}
