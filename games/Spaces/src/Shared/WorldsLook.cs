// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>The contents of <c>placeholder_worlds.json</c>: how the open worlds in 3D look by day.</summary>
internal sealed record WorldsLook
{
    public const string FileName = "placeholder_worlds.json";

    public static DataFormat<WorldsLook> Format { get; } = new(
        "worlds", version: 1, "How the open worlds in 3D look by day, in every space.", SharedJson.Default.WorldsLook);

    [DataValue("The color of the sky above.")]
    public required Color SkyTop { get; init; }

    [DataValue("The color of the sky at the horizon. Far things fade into it.")]
    public required Color Horizon { get; init; }

    [DataValue("The color below the horizon, where there is no ground.")]
    public required Color BelowHorizon { get; init; }

    [DataValue("Where the haze begins.", Minimum = 0, Maximum = 1000)]
    public required float HazeStart { get; init; }

    [DataValue("How far behind its beginning the haze hides half of every color.", Minimum = 1, Maximum = 10000)]
    public required float HazeHalf { get; init; }

    [DataValue("The way that the light of the sun goes.")]
    public required WorldPlace SunDirection { get; init; }

    [DataValue("How strong the sun is.", Minimum = 0, Maximum = 5)]
    public required float SunStrength { get; init; }

    [DataValue("How strong the light in the shade is.", Minimum = 0, Maximum = 5)]
    public required float ShadeStrength { get; init; }

    [DataValue("How far around the player shadows are seen.", Minimum = 5, Maximum = 500)]
    public required float ShadowDistance { get; init; }

    [DataValue("How strongly the dark halves of a ball differ from its bright ones. They show that it rolls.", Minimum = 0, Maximum = 1)]
    public required float BallPattern { get; init; }
}
