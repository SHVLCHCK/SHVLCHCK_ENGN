// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.ChaseCameras;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;

namespace Shvlchck.Games.Spaces.Physics.Floating;

/// <summary>The contents of <c>placeholder_floating.json</c>. The waves are in <c>placeholder_sea.json</c>, which SFXEDTR can change.</summary>
internal sealed record FloatingFile
{
    public const string FileName = "physics/floating/placeholder_floating.json";
    public const string SeaFileName = "physics/floating/placeholder_sea.json";

    public static DataFormat<FloatingFile> Format { get; } = new(
        "floating", version: 1, "A boat and crates that float on the sea.", FloatingJson.Default.FloatingFile);

    [DataValue("How fast things fall.", Minimum = 1, Maximum = 100)]
    public required float Gravity { get; init; }

    [DataValue("The boat of the player.")]
    public required BoatSettings Boat { get; init; }

    [DataValue("The crates.")]
    public required IReadOnlyList<CrateSettings> Crates { get; init; }

    [DataValue("How high above the water a crate begins to fall.", Minimum = 0, Maximum = 50)]
    public required float DropHeight { get; init; }

    [DataValue("How far in front of the boat it falls.", Minimum = 0, Maximum = 100)]
    public required float DropAhead { get; init; }

    [DataValue("How far the boat can go from the middle before it is put back there.", Minimum = 10, Maximum = 1000)]
    public required float Reach { get; init; }

    [DataValue("How wide and deep the part of the sea is on which rings run.", Minimum = 5, Maximum = 200)]
    public required float RingArea { get; init; }

    [DataValue("How large the smallest piece of a ring is. Less is smoother and takes more time.", Minimum = 0.02, Maximum = 2)]
    public required float RingCell { get; init; }

    [DataValue("The camera behind the boat.")]
    public required ChaseCameraSettings Camera { get; init; }

    [DataValue("The sound when something falls into the water.", FileExtension = ".wav")]
    public required string SplashSound { get; init; }

    [DataValue("The line at the top.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }
}

/// <summary>How the boat is built, and how it drives.</summary>
internal sealed record BoatSettings
{
    [DataValue("How wide, high and long it is.")]
    public required WorldPlace Size { get; init; }

    [DataValue("How much it weighs.", Minimum = 1, Maximum = 100000)]
    public required float Mass { get; init; }

    [DataValue("How heavy it is compared with water. 0.5 floats half in the water.", Minimum = 0.05, Maximum = 0.95)]
    public required float Density { get; init; }

    [DataValue("How much faster it would get in each second without water.", Minimum = 0, Maximum = 100)]
    public required float Push { get; init; }

    [DataValue("The same for driving back.", Minimum = 0, Maximum = 100)]
    public required float PushBack { get; init; }

    [DataValue("How strongly the rudder pushes its rear to the side, in the same way.", Minimum = 0, Maximum = 100)]
    public required float Rudder { get; init; }

    [DataValue("How much of its way to the side it loses in each second. More slides less in turns.", Minimum = 0, Maximum = 20)]
    public required float Keel { get; init; }

    [DataValue("The highest speed of the boat and the crates.", Minimum = 1, Maximum = 100)]
    public required float HighestSpeed { get; init; }
}

/// <summary>A crate that floats.</summary>
internal sealed record CrateSettings
{
    [DataValue("Its middle at the beginning.")]
    public required WorldPlace Middle { get; init; }

    [DataValue("How wide, high and deep it is.", Minimum = 0.2, Maximum = 10)]
    public required float Size { get; init; }

    [DataValue("How heavy it is compared with water. 0.5 floats half in the water.", Minimum = 0.05, Maximum = 0.95)]
    public required float Density { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FloatingFile))]
internal sealed partial class FloatingJson : JsonSerializerContext;
