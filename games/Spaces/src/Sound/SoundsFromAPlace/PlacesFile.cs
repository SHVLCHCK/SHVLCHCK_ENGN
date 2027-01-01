// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Hearing.SoundsFromAPlace;

/// <summary>A sound that goes on and comes from a place.</summary>
internal sealed record PlacedSound
{
    [DataValue("The file from the library of SFXEDTR.", FileExtension = ".json")]
    public required string File { get; init; }

    [DataValue("How far away it is still heard, in tiles.", Minimum = 1, Maximum = 200)]
    public required float Reach { get; init; }

    [DataValue("How loud it is, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float Volume { get; init; }
}

/// <summary>The contents of <c>placeholder_places.json</c>.</summary>
internal sealed record PlacesFile
{
    public const string FileName = "sound/sounds-from-a-place/placeholder_places.json";

    public static DataFormat<PlacesFile> Format { get; } = new(
        "sound-places", version: 1, "A yard, a hall and the sounds in them.", PlacesJson.Default.PlacesFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("How far the player walks between two steps that are heard, in tiles.", Minimum = 0.2, Maximum = 5)]
    public required float StepTiles { get; init; }

    [DataValue("The sound of a step outside.", FileExtension = ".json")]
    public required string StepOutside { get; init; }

    [DataValue("The sound of a step in the hall.", FileExtension = ".json")]
    public required string StepInHall { get; init; }

    [DataValue("The echo of the hall, from the library of SFXEDTR.", FileExtension = ".json")]
    public required string Hall { get; init; }

    [DataValue("The fire in the hall.")]
    public required PlacedSound Fire { get; init; }

    [DataValue("The river. It is heard from the tile of it that is nearest.")]
    public required PlacedSound River { get; init; }

    [DataValue("The bee. Its file also says how it flies.")]
    public required PlacedSound Bee { get; init; }

    [DataValue("The rain, which is all around and has no place.", FileExtension = ".json")]
    public required string Rain { get; init; }

    [DataValue("How loud the rain is, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float RainVolume { get; init; }

    [DataValue("The color of the river.")]
    public required Color RiverColor { get; init; }

    [DataValue("The color of the floor of the hall.")]
    public required Color HallColor { get; init; }

    [DataValue("The sound of the door.", FileExtension = ".wav")]
    public required string DoorSound { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The line at the top, where {place}, {door} and {rain} are one of the texts below.")]
    public required string TopText { get; init; }

    [DataValue("What the line calls the yard.")]
    public required string YardText { get; init; }

    [DataValue("What the line calls the hall.")]
    public required string HallText { get; init; }

    [DataValue("The word for an open door.")]
    public required string OpenText { get; init; }

    [DataValue("The word for a closed door.")]
    public required string ClosedText { get; init; }

    [DataValue("The words for when it rains.")]
    public required string RainText { get; init; }

    [DataValue("The words for when it does not rain.")]
    public required string DryText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The map. Its marks are 'player', 'hall' for the floor inside, 'door', 'fire', 'river' and 'bee'. The fire is in the hall.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PlacesFile))]
internal sealed partial class PlacesJson : JsonSerializerContext;
