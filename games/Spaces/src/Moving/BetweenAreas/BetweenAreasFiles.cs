// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;
using Shvlchck.Travel;

namespace Shvlchck.Games.Spaces.Moving.BetweenAreas;

/// <summary>The contents of <c>placeholder_between-areas.json</c>: everything that all areas share.</summary>
internal sealed record BetweenAreasFile
{
    public const string FileName = "moving/between-areas/placeholder_between-areas.json";

    public static DataFormat<BetweenAreasFile> Format { get; } = new(
        "between-areas", version: 1, "Several areas with ways between them.", BetweenAreasJson.Default.BetweenAreasFile);

    [DataValue("The files of all areas. The player begins in the first one.", FileExtension = ".json")]
    public required IReadOnlyList<string> Areas { get; init; }

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("How much of an area the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("How the picture gets dark and bright again on the way.")]
    public required FadeSettings Fade { get; init; }

    [DataValue("The line at the top, where {area} is the name of the area.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {move-up}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sound when the player goes into another area.", FileExtension = ".wav")]
    public required string LeaveSound { get; init; }
}

/// <summary>The contents of the file of one area, such as <c>placeholder_first-area.json</c>.</summary>
internal sealed record AreaFile
{
    public static DataFormat<AreaFile> Format { get; } = new(
        "area", version: 1, "One area: its map and its ways out.", BetweenAreasJson.Default.AreaFile);

    [DataValue("The name that the player reads.")]
    public required string Name { get; init; }

    [DataValue("The color of the tiles that lead out.")]
    public required Color ExitColor { get; init; }

    [DataValue("The ways out, by the marks of their tiles.")]
    public required IReadOnlyDictionary<string, AreaExit> Exits { get; init; }

    [DataValue("The map. In the first area, the player begins at the mark 'player'. The marks of 'exits' lead out.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BetweenAreasFile))]
[JsonSerializable(typeof(AreaFile))]
internal sealed partial class BetweenAreasJson : JsonSerializerContext;
