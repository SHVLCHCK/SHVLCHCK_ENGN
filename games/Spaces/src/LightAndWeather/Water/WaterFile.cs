// 270101_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Spaces.LightAndWeather.Water;

/// <summary>The contents of <c>placeholder_water.json</c>. Each water has a file of its own, which SFXEDTR can change.</summary>
internal sealed record WaterFile
{
    public const string Folder = "light-and-weather/water/";
    public const string FileName = Folder + "placeholder_water.json";
    public const string RiverFileName = Folder + "placeholder_quiet-river.json";
    public const string FallFileName = Folder + "placeholder_waterfall.json";

    public static DataFormat<WaterFile> Format { get; } = new(
        "water", version: 1, "A lake to swim in, and a river with a waterfall.", WaterJson.Default.WaterFile);

    [DataValue("The camera.")]
    public required StillCamera Camera { get; init; }

    [DataValue("The blocks of the land and of the ground below the water.")]
    public required IReadOnlyList<WorldBlock> Land { get; init; }

    [DataValue("The lake.")]
    public required LakeSettings Lake { get; init; }

    [DataValue("Who swims in the lake.")]
    public required SwimmerSettings Swimmer { get; init; }

    [DataValue("The river.")]
    public required RiverSettings River { get; init; }

    [DataValue("The line at the top. {water} becomes the name of the water in the lake.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }
}

/// <summary>A lake with four straight sides.</summary>
internal sealed record LakeSettings
{
    [DataValue("The middle of the water. Its Y is how high the water is.")]
    public required WorldPlace Middle { get; init; }

    [DataValue("How wide it is, from left to right.", Minimum = 1, Maximum = 100)]
    public required float Width { get; init; }

    [DataValue("How deep it is, from far to near.", Minimum = 1, Maximum = 100)]
    public required float Depth { get; init; }

    [DataValue("How large the cells are in which rings are worked out.", Minimum = 0.02, Maximum = 1)]
    public required float RingCell { get; init; }

    [DataValue("The waters that the key goes through.", FileExtension = ".json")]
    public required IReadOnlyList<string> Waters { get; init; }
}

/// <summary>Somebody who swims.</summary>
internal sealed record SwimmerSettings
{
    [DataValue("How fast they swim.", Minimum = 0.1, Maximum = 20)]
    public required float Speed { get; init; }

    [DataValue("How wide, high and deep they are.")]
    public required WorldPlace Size { get; init; }

    [DataValue("How far they swim from one ring to the next.", Minimum = 0.05, Maximum = 5)]
    public required float RingEvery { get; init; }

    [DataValue("How deep such a ring begins.", Minimum = 0.01, Maximum = 1)]
    public required float RingDepth { get; init; }

    [DataValue("How deep the ring of a splash begins.", Minimum = 0.01, Maximum = 2)]
    public required float SplashDepth { get; init; }

    [DataValue("The sound of a splash.", FileExtension = ".wav")]
    public required string SplashSound { get; init; }
}

/// <summary>A river.</summary>
internal sealed record RiverSettings
{
    [DataValue("The places it flows through, from its beginning to its end. At least two.")]
    public required IReadOnlyList<RiverPlaceSettings> Places { get; init; }

    [DataValue("The rocks in it. The water goes around a circle that is as wide as the block.")]
    public required IReadOnlyList<WorldBlock> Rocks { get; init; }

    [DataValue("The block that drifts down the river. After the end it begins again at this place.")]
    public required WorldBlock Drift { get; init; }

    [DataValue("How fast that block falls at the waterfall.", Minimum = 0.1, Maximum = 50)]
    public required float DriftFallSpeed { get; init; }
}

/// <summary>A place that the river flows through.</summary>
internal sealed record RiverPlaceSettings
{
    [DataValue("The middle of the river. Its Y is how high the water is.")]
    public required WorldPlace Middle { get; init; }

    [DataValue("How wide the river is. Water is faster where it is narrow.", Minimum = 0.5, Maximum = 100)]
    public required float Width { get; init; }

    [DataValue("How far the water falls here. Left out, there is no waterfall.", Minimum = 0, Maximum = 100)]
    public float? Fall { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(WaterFile))]
internal sealed partial class WaterJson : JsonSerializerContext;
