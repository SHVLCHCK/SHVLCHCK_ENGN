// 270101_code
// 270101_documentation
namespace Shvlchck.Cli.Places;

/// <summary>Everything that a place of Common Ground needs in a game. All paths have slashes.</summary>
internal sealed record PlaceNeeds
{
    /// <summary>The place.</summary>
    public required Place Place { get; init; }

    /// <summary>The namespace of its class, without that of the game, such as <c>Fights.FromAbove</c>.</summary>
    public required string Namespace { get; init; }

    /// <summary>Its C# files, from the src folder.</summary>
    public required IReadOnlyList<string> Code { get; init; }

    /// <summary>Its tests, from the folder of the tests.</summary>
    public required IReadOnlyList<string> Tests { get; init; }

    /// <summary>The files in its own data folder, from the data folder of the game.</summary>
    public required IReadOnlyList<string> Data { get; init; }

    /// <summary>The data files that other places use too, such as sounds and the looks of the stand-ins.</summary>
    public required IReadOnlyList<string> SharedData { get; init; }

    /// <summary>The names of the schemas that belong to the game, such as <c>talk.schema.json</c>.</summary>
    public required IReadOnlyList<string> Schemas { get; init; }

    /// <summary>The descriptions from which simple sounds are made, from the src folder.</summary>
    public required IReadOnlyList<string> Sounds { get; init; }

    /// <summary>The names in input.json that the player presses in it.</summary>
    public required IReadOnlyList<string> Actions { get; init; }

    /// <summary>The engine's libraries that its code names.</summary>
    public required IReadOnlyList<string> Libraries { get; init; }

    /// <summary>The settings that only matter to some games, such as <c>voicesVolume</c>.</summary>
    public required IReadOnlyList<string> Settings { get; init; }
}
