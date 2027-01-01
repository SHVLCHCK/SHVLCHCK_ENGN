// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.RaceViews.Tests;

/// <summary>Looks for the tests, with a different color for each part.</summary>
internal static class TestLooks
{
    public static TrackMapLook Map { get; } = new()
    {
        Size = 190f,
        Margin = 26f,
        RoadWidth = 6f,
        EdgeWidth = 3f,
        DotSize = 11f,
        PlayerDotSize = 14f,
        Road = Color.White,
        Edge = Color.Black,
        StartLine = new Color(1f, 0.5f, 0f),
        PlayerRing = new Color(1f, 1f, 0f),
    };

    public static SpeedDialLook Dial { get; } = new()
    {
        Radius = 88f,
        Margin = 22f,
        SpeedPerMeter = 3.6f,
        Unit = "km/h",
        GearText = "Gear {gear}",
        ReverseText = "Reverse",
        MostSpeed = 160f,
        MarkStep = 20f,
        HighSpeed = 130f,
        NumberHeight = 52f,
        SmallHeight = 22f,
        Face = new Color(0f, 0f, 1f),
        Marks = Color.White,
        HighMarks = new Color(1f, 0f, 0f),
        Needle = new Color(1f, 1f, 0f),
        Text = Color.White,
    };

    public static RaceSignsLook Signs { get; } = new()
    {
        PlaceText = "Place {place} of {cars}",
        LapText = "Lap {lap} of {laps}",
        TimeText = "{time} / {race}",
        StartText = "Go",
        LapDoneText = "Lap {time}",
        WrongWayText = "Wrong way",
        MissedText = "Missed",
        MessageSeconds = 1f,
        Margin = 24f,
        LineHeight = 34f,
        MessageHeight = 48f,
        CountdownHeight = 150f,
        MessageTop = 130f,
        Text = Color.White,
        Message = new Color(1f, 1f, 0f),
        Shadow = Color.Black,
    };
}
