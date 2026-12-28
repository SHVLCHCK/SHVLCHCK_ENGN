// 261227_code
// 261227_documentation
namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>Somebody as the picture shows them. They move softly, while the stage changes at once.</summary>
internal sealed class ShownFigure
{
    private const float AlmostAway = 0.01f;

    public ShownFigure(string name, float spot, float secondsBehind, int stepsPerSecond)
    {
        Name = name;
        Spot = new ShownValue(secondsBehind, stepsPerSecond);
        Presence = new ShownValue(secondsBehind, stepsPerSecond);
        Brightness = new ShownValue(secondsBehind, stepsPerSecond);
        Look = new ShownValue(secondsBehind, stepsPerSecond);
        Spot.JumpTo(spot);
        Brightness.JumpTo(1f);
    }

    /// <summary>The name in <c>cast.json</c>.</summary>
    public string Name { get; }

    /// <summary>Where the middle is when they are there.</summary>
    public ShownValue Spot { get; }

    /// <summary>How much they are there, from 0 for away to 1.</summary>
    public ShownValue Presence { get; }

    /// <summary>How bright they are. Who speaks is the brightest.</summary>
    public ShownValue Brightness { get; }

    /// <summary>Where they look, from -1 for left to 1 for right. 0 is at the player.</summary>
    public ShownValue Look { get; }

    /// <summary>How open the mouth is, from 0 to 1.</summary>
    public float MouthOpenness { get; set; }

    public bool IsBlinking { get; set; }

    /// <summary>True while they go away.</summary>
    public bool IsLeaving { get; set; }

    public bool IsAway => IsLeaving && Presence.Value < AlmostAway;
}
