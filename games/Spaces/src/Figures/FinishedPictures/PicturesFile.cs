// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Figures.FinishedPictures;

/// <summary>The contents of <c>placeholder_pictures.json</c>. The pictures of the figure are described in <c>placeholder_figure.json</c>.</summary>
internal sealed record PicturesFile
{
    public const string FileName = "figures/finished-pictures/placeholder_pictures.json";
    public const string FigureFileName = "figures/finished-pictures/placeholder_figure.json";

    public static DataFormat<PicturesFile> Format { get; } = new(
        "pictures", version: 1, "A map with a figure that is drawn picture by picture.", PicturesJson.Default.PicturesFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The line at the top, where {animation} is what the figure does, and {cell} the number of the picture.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sound when the hand of the figure is at the top.", FileExtension = ".wav")]
    public required string WaveSound { get; init; }

    [DataValue("The map. The player begins at the mark 'player'.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PicturesFile))]
internal sealed partial class PicturesJson : JsonSerializerContext;
