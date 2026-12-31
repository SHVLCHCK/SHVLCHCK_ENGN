// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.MapViews;

namespace Shvlchck.FightViews;

/// <summary>How a hero looks who is seen from above, for data files.</summary>
public sealed record HeroLook
{
    /// <summary>Gets the pictures and the shadow.</summary>
    [DataValue("The pictures and the shadow.")]
    public required MapFigureLook Figure { get; init; }

    /// <summary>Gets from which speed on the hero runs instead of walking, in tiles per second.</summary>
    [DataValue("From which speed on the hero runs instead of walking, in tiles per second.", Minimum = 0, Maximum = 100)]
    public required float RunsFrom { get; init; }

    /// <summary>Gets how long the hero is white after a hit.</summary>
    [DataValue("How long the hero is white after a hit.", Minimum = 0, Maximum = 2)]
    public required float SecondsOfWhite { get; init; }

    /// <summary>Gets how long the hero is pale and then not, while nothing can hit the hero after a hit.</summary>
    [DataValue("How long the hero is pale and then not, while nothing can hit the hero after a hit.", Minimum = 0.02, Maximum = 1)]
    public required float SecondsOfBlink { get; init; }

    /// <summary>Gets how much of the hero is seen while pale, from 0 to 1.</summary>
    [DataValue("How much of the hero is seen while pale, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float OpacityOfBlink { get; init; }
}

/// <summary>How a hero looks who is seen from the side, for data files.</summary>
public sealed record SideHeroLook
{
    /// <summary>Gets the pictures.</summary>
    [DataValue("The pictures.")]
    public required SideFigureLook Figure { get; init; }

    /// <summary>Gets from which speed on the hero runs instead of walking.</summary>
    [DataValue("From which speed on the hero runs instead of walking, in tiles per second.", Minimum = 0, Maximum = 100)]
    public required float RunsFrom { get; init; }

    /// <summary>Gets how long the hero is pale and then not, after a hit.</summary>
    [DataValue("How long the hero is pale and then not, while nothing can hit the hero after a hit.", Minimum = 0.02, Maximum = 1)]
    public required float SecondsOfBlink { get; init; }

    /// <summary>Gets how much of the hero is seen while pale.</summary>
    [DataValue("How much of the hero is seen while pale, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float OpacityOfBlink { get; init; }
}
