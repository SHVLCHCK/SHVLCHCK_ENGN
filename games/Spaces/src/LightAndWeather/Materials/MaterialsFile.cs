// 270101_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Spaces.LightAndWeather.Materials;

/// <summary>The contents of <c>placeholder_materials.json</c>. Each material has a file of its own, which SFXEDTR can change.</summary>
internal sealed record MaterialsFile
{
    public const string FileName = "light-and-weather/materials/placeholder_materials.json";

    public static DataFormat<MaterialsFile> Format { get; } = new(
        "materials", version: 1, "A row of blocks that are made of different materials.", MaterialsJson.Default.MaterialsFile);

    [DataValue("The camera, when it shows the first thing.")]
    public required StillCamera Camera { get; init; }

    [DataValue("How many seconds the camera takes for half of the way to the next thing.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsForHalf { get; init; }

    [DataValue("The things, from left to right.")]
    public required IReadOnlyList<MaterialThing> Things { get; init; }

    [DataValue("How far it is from one thing to the next.", Minimum = 0.5, Maximum = 50)]
    public required float SpaceBetween { get; init; }

    [DataValue("How wide each thing is.", Minimum = 0.1, Maximum = 20)]
    public required float Size { get; init; }

    [DataValue("How fast the things turn, in degrees each second.", Minimum = -360, Maximum = 360)]
    public required float DegreesPerSecond { get; init; }

    [DataValue("The file with the material of the floor.", FileExtension = ".json")]
    public required string Floor { get; init; }

    [DataValue("The blocks behind and around the things. They are also what the things mirror.")]
    public required IReadOnlyList<WorldBlock> Blocks { get; init; }

    [DataValue("The line at the top. {material} becomes the name of the material, and {wet} says whether it is wet.")]
    public required string TopText { get; init; }

    [DataValue("The words for a wet thing.")]
    public required string WetText { get; init; }

    [DataValue("The words for a dry thing.")]
    public required string DryText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }
}

/// <summary>One of the things.</summary>
internal sealed record MaterialThing
{
    [DataValue("The file with its material.", FileExtension = ".json")]
    public required string File { get; init; }

    [DataValue("The light it gives, such as lava. Left out, it gives none. A material that glows does not light other things by itself.")]
    public ThingLight? Light { get; init; }
}

/// <summary>The light beside a thing that glows.</summary>
internal sealed record ThingLight
{
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How far it reaches.", Minimum = 0.1, Maximum = 50)]
    public required float Reach { get; init; }

    [DataValue("How strong it is.", Minimum = 0, Maximum = 20)]
    public required float Strength { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MaterialsFile))]
internal sealed partial class MaterialsJson : JsonSerializerContext;
