// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.MapViews;

namespace Shvlchck.BattleViews;

/// <summary>Somebody as the picture shows them now, which is a little behind the rules.</summary>
public sealed class ShownFighter
{
    /// <summary>The animation of somebody who does nothing.</summary>
    public const string Stand = "stand";

    /// <summary>The animation of somebody who goes.</summary>
    public const string Walk = "walk";

    internal ShownFighter(MapFigureMotion motion, BattleFigureLook figure)
    {
        Motion = motion;
        Figure = figure;
    }

    /// <summary>Gets the movement that shows.</summary>
    public MapFigureMotion Motion { get; }

    /// <summary>Gets how this one looks.</summary>
    public BattleFigureLook Figure { get; }

    /// <summary>Gets whether this one is on the map.</summary>
    public bool IsHere { get; internal set; }

    /// <summary>Gets the health that shows.</summary>
    public int Health { get; internal set; }

    /// <summary>Gets the names of the conditions that show, in the order in which they came.</summary>
    public IReadOnlyList<string> Conditions => ShownConditions;

    /// <summary>Gets the tile, with parts of tiles on the way to another one.</summary>
    public Vector2 Place { get; internal set; }

    /// <summary>Gets the place before the last step.</summary>
    public Vector2 PreviousPlace { get; internal set; }

    /// <summary>Gets where this one looks.</summary>
    public Vector2 Look { get; internal set; }

    internal List<string> ShownConditions { get; } = [];

    /// <summary>What they do besides standing and walking, and for how long.</summary>
    internal (string Name, float Seconds, float SecondsLeft) Movement { get; set; } = (Stand, 0f, 0f);
}
