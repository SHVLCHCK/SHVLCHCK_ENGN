// 270101_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.LightAndWeather.LampsAndNight;

/// <summary>The contents of <c>placeholder_lamps.json</c>. What the lamps look like is in <c>placeholder_models.json</c>.</summary>
internal sealed record LampsFile
{
    public const string FileName = "light-and-weather/lamps-and-night/placeholder_lamps.json";
    public const string ModelsFileName = "light-and-weather/lamps-and-night/placeholder_models.json";

    public static DataFormat<LampsFile> Format { get; } = new(
        "lamps", version: 1, "A street at night with lamps, seen in 3D and as a flat map.", LampsJson.Default.LampsFile);

    [DataValue("The street, and who walks in it.")]
    public required BlockWorldSettings World { get; init; }

    [DataValue("The map, seen from above.")]
    public required TileMapEntry Map { get; init; }

    [DataValue("The color of the sky.")]
    public required Color Sky { get; init; }

    [DataValue("The color of the moon's light.")]
    public required Color Moon { get; init; }

    [DataValue("How strong the moon shines in 3D.", Minimum = 0, Maximum = 2)]
    public required float MoonStrength { get; init; }

    [DataValue("How strong the light from everywhere is in 3D.", Minimum = 0, Maximum = 2)]
    public required float ShadeStrength { get; init; }

    [DataValue("The light on the flat map where no lamp shines.")]
    public required Color FlatNight { get; init; }

    [DataValue("The lamp that the player carries.")]
    public required LampSettings Carried { get; init; }

    [DataValue("The lamps that stand on the map. Each kind has the name of a mark.")]
    public required IReadOnlyDictionary<string, LampSettings> Lamps { get; init; }

    [DataValue("The view of the flat map.")]
    public required LevelViewSettings View { get; init; }

    [DataValue("The sound when the lamps go on or out.", FileExtension = ".wav")]
    public required string SwitchSound { get; init; }

    [DataValue("The line at the top in 3D.")]
    public required string SpaceText { get; init; }

    [DataValue("The line at the top for the flat map.")]
    public required string FlatText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }
}

/// <summary>A kind of lamp.</summary>
internal sealed record LampSettings
{
    [DataValue("The color of its light.")]
    public required Color Color { get; init; }

    [DataValue("How far it reaches, in tiles.", Minimum = 0.5, Maximum = 50)]
    public required float Reach { get; init; }

    [DataValue("How strong it is in 3D. It gets weaker with the distance, as real light does.", Minimum = 0, Maximum = 20)]
    public required float Strength { get; init; }

    [DataValue("How strong it is on the flat map.", Minimum = 0, Maximum = 5)]
    public required float FlatStrength { get; init; }

    [DataValue("How high above the ground it is, in tiles.", Minimum = 0, Maximum = 20)]
    public required float TilesUp { get; init; }

    [DataValue("How wide its cone is when it shines only down, in degrees. Left out, it shines to all sides.", Minimum = 1, Maximum = 180)]
    public float? ConeDegrees { get; init; }

    [DataValue("How much of its light comes and goes, as with a flame. Left out, it is steady.", Minimum = 0, Maximum = 1)]
    public float? Flicker { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(LampsFile))]
internal sealed partial class LampsJson : JsonSerializerContext;
