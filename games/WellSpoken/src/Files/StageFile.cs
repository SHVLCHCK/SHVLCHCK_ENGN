// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>The contents of <c>stage.json</c>: where people stand, and in which light.</summary>
internal sealed record StageFile
{
    public const string FileName = "stage.json";

    public static DataFormat<StageFile> Format { get; } = new(
        "stage", version: 1, "Where people stand, and in which light.", WellSpokenJson.Default.StageFile);

    [DataValue("The width of the picture that all places and sizes of people and places are for.", Minimum = 100, Maximum = 10000)]
    public required float DesignWidth { get; init; }

    [DataValue("The height of that picture.", Minimum = 100, Maximum = 10000)]
    public required float DesignHeight { get; init; }

    [DataValue("How many of these units one pixel of a painted picture is wide and high.", Minimum = 0.1, Maximum = 100)]
    public required float UnitsPerPixel { get; init; }

    [DataValue("The place behind the title screen, by its name in places.json.")]
    public required string TitlePlace { get; init; }

    [DataValue("Where the middle of somebody is at each spot, from the left edge.")]
    public required SpotPlaces Spots { get; init; }

    [DataValue("How far the picture is behind when it gets bright after a change of the place, in seconds.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsOfPlaceChange { get; init; }

    [DataValue("How dark everybody is who does not speak. 1 is as bright as the speaker.", Minimum = 0, Maximum = 1)]
    public required float BrightnessOfListeners { get; init; }

    [DataValue("The color of the eyes and the mouth of a jar.")]
    public required Color FaceColor { get; init; }

    [DataValue("The color of the wax on a jar.")]
    public required Color WaxColor { get; init; }

    public float FindPlace(StageSpot spot)
    {
        return spot switch
        {
            StageSpot.FarLeft => Spots.FarLeft,
            StageSpot.Left => Spots.Left,
            StageSpot.Middle => Spots.Middle,
            StageSpot.Right => Spots.Right,
            StageSpot.FarRight => Spots.FarRight,
            _ => throw new ArgumentOutOfRangeException(nameof(spot), spot, "There is no such spot."),
        };
    }
}

/// <summary>Where the spots of the stage are.</summary>
internal sealed record SpotPlaces
{
    [DataValue("The spot farLeft.", Minimum = 0, Maximum = 10000)]
    public required float FarLeft { get; init; }

    [DataValue("The spot left.", Minimum = 0, Maximum = 10000)]
    public required float Left { get; init; }

    [DataValue("The spot middle.", Minimum = 0, Maximum = 10000)]
    public required float Middle { get; init; }

    [DataValue("The spot right.", Minimum = 0, Maximum = 10000)]
    public required float Right { get; init; }

    [DataValue("The spot farRight.", Minimum = 0, Maximum = 10000)]
    public required float FarRight { get; init; }
}
