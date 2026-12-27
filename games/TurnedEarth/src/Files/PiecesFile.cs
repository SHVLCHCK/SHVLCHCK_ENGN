// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>The contents of <c>pieces.json</c>: what everybody can do.</summary>
internal sealed record PiecesFile
{
    public const string FileName = "pieces.json";

    public static DataFormat<PiecesFile> Format { get; } = new(
        "pieces", version: 1, "What the people and animals of the battles can do.", TurnedEarthJson.Default.PiecesFile);

    [DataValue(
        "How many more hearts somebody loses who is pushed against a wall, water, a tree, the edge of the map or somebody else.",
        Minimum = 0,
        Maximum = 100)]
    public required int HeartsForPushAgainst { get; init; }

    [DataValue("Everybody by name. The maps of the battles use these names, and look.json has a color for each of them.")]
    public required IReadOnlyDictionary<string, PieceEntry> Pieces { get; init; }
}

/// <summary>What everybody of one kind can do.</summary>
internal sealed record PieceEntry
{
    [DataValue("The name that the player reads.")]
    public required string Name { get; init; }

    [DataValue("How many tiles it is wide and high.", Minimum = 1, Maximum = 4)]
    public required int Size { get; init; }

    [DataValue("How many hearts it begins a battle with.", Minimum = 1, Maximum = 100)]
    public required int Hearts { get; init; }

    [DataValue("How many steps it can go in one turn.", Minimum = 0, Maximum = 100)]
    public required int Steps { get; init; }

    [DataValue("How it strikes somebody right beside it.")]
    public required BlowEntry Strike { get; init; }

    public PieceKind ToKind(string key)
    {
        return new PieceKind(key, Name, Size, Hearts, Steps, new Blow(Strike.Name, Strike.Hearts, Strike.Pushes));
    }
}

/// <summary>A blow.</summary>
internal sealed record BlowEntry
{
    [DataValue("What it strikes with, as the player reads it.")]
    public required string Name { get; init; }

    [DataValue("How many hearts the blow takes away.", Minimum = 0, Maximum = 100)]
    public required int Hearts { get; init; }

    [DataValue("True when the blow pushes whoever is struck one tile back.")]
    public required bool Pushes { get; init; }
}
