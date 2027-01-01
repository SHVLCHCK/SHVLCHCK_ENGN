// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.LightAndWeather.SkyAndWeather;

/// <summary>
/// The contents of <c>placeholder_sky-and-weather.json</c>. The sky and each weather have a file of their own, which SFXEDTR can change.
/// </summary>
internal sealed record SkyFile
{
    public const string Folder = "light-and-weather/sky-and-weather/";
    public const string FileName = Folder + "placeholder_sky-and-weather.json";
    public const string ModelsFileName = Folder + "placeholder_models.json";
    public const string SkyFileName = Folder + "placeholder_whole-day.json";

    public static DataFormat<SkyFile> Format { get; } = new(
        "sky-and-weather", version: 1, "A meadow on which the day goes by and the weather changes.", SkyJson.Default.SkyFile);

    [DataValue("The meadow, and who walks on it.")]
    public required BlockWorldSettings World { get; init; }

    [DataValue("The map, seen from above.")]
    public required TileMapEntry Map { get; init; }

    [DataValue("The weathers, in the order in which the key goes through them.")]
    public required IReadOnlyList<WeatherChoice> Weathers { get; init; }

    [DataValue("How many seconds a weather takes to come up or go away.", Minimum = 0.1, Maximum = 60)]
    public required float SecondsToChange { get; init; }

    [DataValue("How many times faster the day goes by while the key is held.", Minimum = 1, Maximum = 100)]
    public required float TimesFaster { get; init; }

    [DataValue("How strongly very bright things glare, such as the sun.", Minimum = 0, Maximum = 1)]
    public required float Glare { get; init; }

    [DataValue("The flag, which moves in the wind. It hangs at each mark 'flag'.")]
    public required FlagSettings Flag { get; init; }

    [DataValue("The footprints, which are seen in snow.")]
    public required FootprintSettings Footprints { get; init; }

    [DataValue("The line at the top. {time} becomes the time of day, and {weather} the name of the weather.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }
}

/// <summary>One of the weathers.</summary>
internal sealed record WeatherChoice
{
    [DataValue("The name that the player reads.")]
    public required string Name { get; init; }

    [DataValue("The file with the weather, or nothing for a clear day.", FileExtension = ".json")]
    public string? File { get; init; }
}

/// <summary>A flag.</summary>
internal sealed record FlagSettings
{
    [DataValue("How wide it is, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float Width { get; init; }

    [DataValue("How high it is, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("How high its upper edge is above the ground, in tiles.", Minimum = 0.1, Maximum = 50)]
    public required float TilesUp { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }
}

/// <summary>What the feet of the player leave in the snow.</summary>
internal sealed record FootprintSettings
{
    [DataValue("How far it is from one to the next, in tiles.", Minimum = 0.1, Maximum = 5)]
    public required float StepLength { get; init; }

    [DataValue("How far each foot is beside the middle, in tiles.", Minimum = 0, Maximum = 2)]
    public required float Aside { get; init; }

    [DataValue("How long a foot is, in tiles.", Minimum = 0.1, Maximum = 2)]
    public required float Length { get; init; }

    [DataValue("How deep it goes in.", Minimum = 0.01, Maximum = 1)]
    public required float Depth { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SkyFile))]
internal sealed partial class SkyJson : JsonSerializerContext;
