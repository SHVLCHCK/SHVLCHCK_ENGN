// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Story.PaintedPlaces;

/// <summary>The contents of <c>placeholder_painted-places.json</c>. The places themselves are in a file of the engine beside it.</summary>
internal sealed record TourFile
{
    public const string FileName = "story/painted-places/placeholder_painted-places.json";
    public const string PlacesFileName = "story/painted-places/placeholder_places.json";

    public static DataFormat<TourFile> Format { get; } = new(
        "painted-places-tour", version: 1, "A walk through painted places.", TourJson.Default.TourFile);

    [DataValue("The places in the order in which they come, at least one.")]
    public required IReadOnlyList<TourStop> Stops { get; init; }

    [DataValue("What happens when somebody uses a thing, by the names in the file with the places.")]
    public required IReadOnlyDictionary<string, UsedThing> Things { get; init; }

    [DataValue("The blue block.")]
    public required TourPerson Person { get; init; }

    [DataValue("The line at the top. {words} is what there is to say.")]
    public required string TopText { get; init; }

    [DataValue("The same while something is beside the player. {thing} is its name.")]
    public required string NearText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {change}, become keys.")]
    public required string HelpText { get; init; }
}

/// <summary>A place on the walk.</summary>
internal sealed record TourStop
{
    [DataValue("The name of the place.")]
    public required string Place { get; init; }

    [DataValue("What the line at the top says there.")]
    public required string Words { get; init; }
}

/// <summary>What happens when somebody uses a thing.</summary>
internal sealed record UsedThing
{
    [DataValue("What the line at the top says then.")]
    public required string Words { get; init; }

    [DataValue("The fact that becomes true, or not true any more when it was. The places decide what it changes.")]
    public string? Changes { get; init; }

    [DataValue("Whether only a click reaches it, such as the moon. Without it, the block can use it when it is beside it.")]
    public bool? IsFarAway { get; init; }

    [DataValue("The place to which it leads, such as a door.")]
    public string? LeadsTo { get; init; }
}

/// <summary>The block that walks through the places. All sizes are in pixels of the pictures.</summary>
internal sealed record TourPerson
{
    [DataValue("The width.", Minimum = 1, Maximum = 1000)]
    public required float Width { get; init; }

    [DataValue("The height.", Minimum = 1, Maximum = 1000)]
    public required float Height { get; init; }

    [DataValue("How fast it walks, in each second.", Minimum = 1, Maximum = 5000)]
    public required float PixelsPerSecond { get; init; }

    [DataValue("How far it can go from the middle.", Minimum = 1, Maximum = 5000)]
    public required float MostAside { get; init; }

    [DataValue("How near a thing has to be to use it.", Minimum = 0, Maximum = 1000)]
    public required float Reach { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(TourFile))]
internal sealed partial class TourJson : JsonSerializerContext;
