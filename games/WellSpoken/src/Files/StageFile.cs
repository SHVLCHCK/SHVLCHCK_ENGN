// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>The contents of <c>stage.json</c>: where people stand, and how they move.</summary>
internal sealed record StageFile
{
    public const string FileName = "stage.json";

    public static DataFormat<StageFile> Format { get; } = new(
        "stage", version: 1, "Where people stand, and how they move.", WellSpokenJson.Default.StageFile);

    [DataValue("The width of the picture that all places and sizes of people and places are for.", Minimum = 100, Maximum = 10000)]
    public required float DesignWidth { get; init; }

    [DataValue("The height of that picture.", Minimum = 100, Maximum = 10000)]
    public required float DesignHeight { get; init; }

    [DataValue("The place behind the title screen, by its name in places.json.")]
    public required string TitlePlace { get; init; }

    [DataValue("Where the middle of somebody is at each spot, from the left edge.")]
    public required SpotPlaces Spots { get; init; }

    [DataValue("How far somebody is behind their goal when they come in or go away, in seconds.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsBehind { get; init; }

    [DataValue("How far the picture is behind when it gets bright after a change of the place, in seconds.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsOfPlaceChange { get; init; }

    [DataValue("How often somebody blinks, in seconds.", Minimum = 0.5, Maximum = 60)]
    public required float SecondsBetweenBlinks { get; init; }

    [DataValue("How long the eyes are closed, in seconds.", Minimum = 0.02, Maximum = 1)]
    public required float SecondsOfBlink { get; init; }

    [DataValue("How dark everybody is who does not speak. 1 is as bright as the speaker.", Minimum = 0, Maximum = 1)]
    public required float BrightnessOfListeners { get; init; }

    [DataValue("The color of eyes and mouths.")]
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
