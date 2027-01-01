// 270101_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Placeholders;

/// <summary>The contents of <c>placeholder_worlds.json</c>: how the open worlds in 3D look by day.</summary>
public sealed record WorldsLook
{
    /// <summary>The name of the file in the data folder.</summary>
    public const string FileName = "placeholder_worlds.json";

    /// <summary>Gets the format, with which a game reads the file.</summary>
    public static DataFormat<WorldsLook> Format { get; } = new(
        "placeholder-worlds", version: 1, "How the open worlds in 3D look by day, everywhere in a game.", PlaceholdersJson.Default.WorldsLook);

    /// <summary>Gets the color of the sky above.</summary>
    [DataValue("The color of the sky above.")]
    public required Color SkyTop { get; init; }

    /// <summary>Gets the color of the sky at the horizon. Far things fade into it.</summary>
    [DataValue("The color of the sky at the horizon. Far things fade into it.")]
    public required Color Horizon { get; init; }

    /// <summary>Gets the color below the horizon, where there is no ground.</summary>
    [DataValue("The color below the horizon, where there is no ground.")]
    public required Color BelowHorizon { get; init; }

    /// <summary>Gets where the haze begins.</summary>
    [DataValue("Where the haze begins.", Minimum = 0, Maximum = 1000)]
    public required float HazeStart { get; init; }

    /// <summary>Gets how far behind its beginning the haze hides half of every color.</summary>
    [DataValue("How far behind its beginning the haze hides half of every color.", Minimum = 1, Maximum = 10000)]
    public required float HazeHalf { get; init; }

    /// <summary>Gets the way that the light of the sun goes.</summary>
    [DataValue("The way that the light of the sun goes.")]
    public required WorldPlace SunDirection { get; init; }

    /// <summary>Gets how strong the sun is.</summary>
    [DataValue("How strong the sun is.", Minimum = 0, Maximum = 5)]
    public required float SunStrength { get; init; }

    /// <summary>Gets how strong the light in the shade is.</summary>
    [DataValue("How strong the light in the shade is.", Minimum = 0, Maximum = 5)]
    public required float ShadeStrength { get; init; }

    /// <summary>Gets how far around the player shadows are seen.</summary>
    [DataValue("How far around the player shadows are seen.", Minimum = 5, Maximum = 500)]
    public required float ShadowDistance { get; init; }

    /// <summary>Gets how strongly the dark halves of a ball differ from its bright ones. They show that it rolls.</summary>
    [DataValue("How strongly the dark halves of a ball differ from its bright ones. They show that it rolls.", Minimum = 0, Maximum = 1)]
    public required float BallPattern { get; init; }
}
