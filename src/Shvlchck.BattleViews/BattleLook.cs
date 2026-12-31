// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.MapViews;

namespace Shvlchck.BattleViews;

/// <summary>How a battle on a map with tiles looks, for data files. The rules are in the two files of the battle.</summary>
public sealed record BattleLook
{
    /// <summary>Gets how many tiles the picture shows from left to right at least.</summary>
    [DataValue("How many tiles the picture shows from left to right at least.", Minimum = 4, Maximum = 100)]
    public required float ViewTilesWide { get; init; }

    /// <summary>Gets how many tiles it shows from top to bottom.</summary>
    [DataValue("How many tiles it shows from top to bottom.", Minimum = 4, Maximum = 100)]
    public required float ViewTilesHigh { get; init; }

    /// <summary>Gets how far the map is above the middle of the picture.</summary>
    [DataValue("How far the map is above the middle of the picture, in tiles, such as for more text below it.", Minimum = -20, Maximum = 20)]
    public required float MapTilesUp { get; init; }

    /// <summary>Gets what stands or lies on the tiles, by their characters in the file of the battle.</summary>
    [DataValue(
        "What stands or lies on the tiles, by their characters in the file of the battle. The names are in the file of the ground. A closed tile "
            + "without one is a wall.")]
    public required IReadOnlyDictionary<string, string> Things { get; init; }

    /// <summary>Gets everybody who fights, by their names in the file of the fighters.</summary>
    [DataValue("Everybody who fights, by their names in the file of the fighters.")]
    public required IReadOnlyDictionary<string, BattleFigureLook> Figures { get; init; }

    /// <summary>Gets the conditions, by their names in the file of the fighters.</summary>
    [DataValue("The conditions, by their names in the file of the fighters.")]
    public required IReadOnlyDictionary<string, BattleConditionLook> Conditions { get; init; }

    /// <summary>Gets how long everything takes.</summary>
    [DataValue("How long everything takes.")]
    public required BattleTimes Seconds { get; init; }

    /// <summary>Gets the colors of the signs on the ground and above the heads.</summary>
    [DataValue("The colors of the signs on the ground and above the heads.")]
    public required BattleColors Colors { get; init; }
}

/// <summary>How somebody looks who fights in a battle, for data files.</summary>
public sealed record BattleFigureLook
{
    /// <summary>Gets the name on the screen.</summary>
    [DataValue("The name on the screen.")]
    public required string Name { get; init; }

    /// <summary>Gets the pictures.</summary>
    [DataValue("The pictures.")]
    public required MapFigureLook Look { get; init; }

    /// <summary>Gets how far the squares for the health are above the feet, in tiles.</summary>
    [DataValue("How far the squares for the health are above the feet, in tiles.", Minimum = 0, Maximum = 10)]
    public required float SignsTilesUp { get; init; }

    /// <summary>Gets the movement of an action.</summary>
    [DataValue("The movement of an action.")]
    public required string Act { get; init; }

    /// <summary>Gets the movement of somebody who loses health.</summary>
    [DataValue("The movement of somebody who loses health.")]
    public required string Hurt { get; init; }

    /// <summary>Gets the movement of somebody who is out.</summary>
    [DataValue("The movement of somebody who is out.")]
    public required string Out { get; init; }
}

/// <summary>How a condition shows, for data files.</summary>
public sealed record BattleConditionLook
{
    /// <summary>Gets the color of its square above the head.</summary>
    [DataValue("The color of its square above the head.")]
    public required Color Color { get; init; }

    /// <summary>Gets what it does, after a name, such as 'is slowed down'.</summary>
    [DataValue("What it does, after a name, such as 'is slowed down'.")]
    public required string Text { get; init; }
}

/// <summary>How long everything takes in the picture of a battle, in seconds, for data files.</summary>
public sealed record BattleTimes
{
    /// <summary>Gets how long going one tile takes.</summary>
    [DataValue("Going one tile.", Minimum = 0.01, Maximum = 5)]
    public required float Tile { get; init; }

    /// <summary>Gets how long being pushed or charging one tile takes.</summary>
    [DataValue("Being pushed or charging one tile.", Minimum = 0.01, Maximum = 5)]
    public required float FastTile { get; init; }

    /// <summary>Gets how long the whole movement of an action takes.</summary>
    [DataValue("The whole movement of an action.", Minimum = 0.01, Maximum = 5)]
    public required float Act { get; init; }

    /// <summary>Gets how long it takes from the beginning of an action until it hits.</summary>
    [DataValue("From its beginning until it hits.", Minimum = 0.01, Maximum = 5)]
    public required float ToHit { get; init; }

    /// <summary>Gets how long losing or getting health takes, or a new condition.</summary>
    [DataValue("Losing or getting health, or a new condition.", Minimum = 0.01, Maximum = 5)]
    public required float Change { get; init; }

    /// <summary>Gets how long somebody takes to leave the map or to come to it.</summary>
    [DataValue("Leaving the map, and coming to it.", Minimum = 0.01, Maximum = 5)]
    public required float Leave { get; init; }

    /// <summary>Gets how long the break between two turns is.</summary>
    [DataValue("The break between two turns.", Minimum = 0.01, Maximum = 5)]
    public required float Turn { get; init; }
}

/// <summary>The colors of the signs in the picture of a battle, for data files.</summary>
public sealed record BattleColors
{
    /// <summary>Gets the color of the tiles where the chosen one can go.</summary>
    [DataValue("Where the chosen one can go.")]
    public required Color Place { get; init; }

    /// <summary>Gets the color of the way there.</summary>
    [DataValue("The way there.")]
    public required Color Way { get; init; }

    /// <summary>Gets the color of the edge of the tile that is pointed at.</summary>
    [DataValue("The edge of the tile that is pointed at.")]
    public required Color Pointer { get; init; }

    /// <summary>Gets the color of the edge around the chosen one.</summary>
    [DataValue("The edge around the chosen one.")]
    public required Color Chosen { get; init; }

    /// <summary>Gets the color of the edge around whoever the action can get at.</summary>
    [DataValue("The edge around whoever the action can get at.")]
    public required Color Target { get; init; }

    /// <summary>Gets the color of what the choice would change.</summary>
    [DataValue("The edge where somebody would be pushed to, and the health that would be lost.")]
    public required Color Foreseen { get; init; }

    /// <summary>Gets the color of the health of the side of the player.</summary>
    [DataValue("Health of the side of the player.")]
    public required Color HeroHealth { get; init; }

    /// <summary>Gets the color of the health of the other side.</summary>
    [DataValue("Health of the others.")]
    public required Color EnemyHealth { get; init; }

    /// <summary>Gets the color of health that is lost.</summary>
    [DataValue("Health that is lost.")]
    public required Color LostHealth { get; init; }
}
