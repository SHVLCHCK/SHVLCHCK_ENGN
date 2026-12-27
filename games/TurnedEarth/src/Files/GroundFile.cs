// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>The contents of <c>ground.json</c>: what each kind of tile costs.</summary>
internal sealed record GroundFile
{
    public const string FileName = "ground.json";

    public static DataFormat<GroundFile> Format { get; } = new(
        "ground", version: 1, "The kinds of ground that a map can have.", TurnedEarthJson.Default.GroundFile);

    [DataValue("The kinds of ground by name. The maps of the battles use these names, and look.json has a color for each of them.")]
    public required IReadOnlyDictionary<string, GroundEntry> Grounds { get; init; }
}

/// <summary>A kind of ground.</summary>
internal sealed record GroundEntry
{
    [DataValue("The name that the player reads.")]
    public required string Name { get; init; }

    [DataValue("How many steps it takes to enter such a tile. Leave it out when nobody can enter it.", Minimum = 1, Maximum = 100)]
    public int? Steps { get; init; }

    public GroundKind ToKind(string key)
    {
        return new GroundKind(key, Name, Steps ?? GridWays.Closed);
    }
}
