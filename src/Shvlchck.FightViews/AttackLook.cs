// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.FightViews;

/// <summary>How warnings, shots and clouds look.</summary>
public sealed record AttackLook
{
    /// <summary>Gets the color of a warning on the ground.</summary>
    [DataValue("The color of a warning on the ground.")]
    public required Color Warning { get; init; }

    /// <summary>Gets the color of the edge up to which a warning is full.</summary>
    [DataValue("The color of the edge up to which a warning is full.")]
    public required Color WarningEdge { get; init; }

    /// <summary>Gets how many pixels of the pictures are on one tile.</summary>
    [DataValue("How many pixels of the pictures are on one tile. Warnings and shots get pixels of the same size.", Minimum = 1, Maximum = 256)]
    public required float PixelsPerTile { get; init; }

    /// <summary>Gets how each shot of the moves looks, by its name.</summary>
    [DataValue("How each shot of the moves looks, by its name.")]
    public required IReadOnlyDictionary<string, ShotLook> Shots { get; init; }

    /// <summary>Gets how each cloud of the moves looks, by its name.</summary>
    [DataValue("How each cloud of the moves looks, by its name. Leave it out when no move leaves one.")]
    public IReadOnlyDictionary<string, CloudLook>? Clouds { get; init; }
}

/// <summary>How one kind of cloud looks.</summary>
public sealed record CloudLook
{
    /// <summary>Gets the color of its edge, up to which it hurts.</summary>
    [DataValue("The color of its edge, up to which it hurts.")]
    public required Color Edge { get; init; }

    /// <summary>Gets the color inside.</summary>
    [DataValue("The color inside.")]
    public required Color Middle { get; init; }
}

/// <summary>How one kind of shot looks: a ball above its shadow.</summary>
public sealed record ShotLook
{
    /// <summary>Gets the color of its edge.</summary>
    [DataValue("The color of its edge.")]
    public required Color Edge { get; init; }

    /// <summary>Gets the color of its middle.</summary>
    [DataValue("The color of its middle.")]
    public required Color Middle { get; init; }

    /// <summary>Gets how far above the ground it flies, in tiles.</summary>
    [DataValue("How far above the ground it flies, in tiles.", Minimum = 0, Maximum = 5)]
    public required float TilesUp { get; init; }
}
