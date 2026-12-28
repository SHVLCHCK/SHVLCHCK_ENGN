// 261228_code
// 261228_documentation
namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>Somebody as the picture shows them. They move softly, while the stage changes at once.</summary>
internal sealed class ShownFigure
{
    private const float AlmostAway = 0.01f;
    private const float AlmostThere = 0.9f;

    /// <param name="name">The name in <c>cast.json</c>.</param>
    /// <param name="person">Moves the person, or null for a jar.</param>
    /// <param name="jar">Opens the jar, or null for a person.</param>
    /// <param name="spot">Where they stand.</param>
    /// <param name="secondsBehind">How far they are behind when they walk.</param>
    /// <param name="secondsOfLight">How far the light on them is behind.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public ShownFigure(
        string name, PersonMovement? person, ShownJar? jar, float spot, float secondsBehind, float secondsOfLight, int stepsPerSecond)
    {
        Name = name;
        Person = person;
        Jar = jar;
        Spot = new ShownValue(secondsBehind, stepsPerSecond);
        Presence = new ShownValue(secondsBehind, stepsPerSecond);
        Brightness = new ShownValue(secondsOfLight, stepsPerSecond);
        Spot.JumpTo(spot);
        Brightness.JumpTo(1f);
    }

    /// <summary>The name in <c>cast.json</c>.</summary>
    public string Name { get; }

    /// <summary>The movement of a person. A jar has none.</summary>
    public PersonMovement? Person { get; }

    /// <summary>What happens to a jar. A person has none.</summary>
    public ShownJar? Jar { get; }

    /// <summary>Where the middle is when they are there, in the unit of <c>stage.json</c>.</summary>
    public ShownValue Spot { get; }

    /// <summary>How much they are there, from 0 for away to 1. People walk that way, and jars appear.</summary>
    public ShownValue Presence { get; }

    /// <summary>How bright they are. Who speaks is the brightest.</summary>
    public ShownValue Brightness { get; }

    /// <summary>How open the mouth is, from 0 to 1.</summary>
    public float MouthOpenness { get; set; }

    /// <summary>The feeling that their face shows, by its name in <c>faces.json</c>, or null.</summary>
    public string? Feeling { get; set; }

    /// <summary>How long the feeling stays when nothing asks for it any more.</summary>
    public int StepsOfFeeling { get; set; }

    /// <summary>True while they go away.</summary>
    public bool IsLeaving { get; private set; }

    /// <summary>Whether they come in and go away on the left side of the picture.</summary>
    public bool IsFromLeft { get; private set; }

    /// <summary>Where they were before the step, for finding out how fast they walk.</summary>
    public float MiddleBefore { get; set; }

    public bool IsAway => IsLeaving && Presence.Value < AlmostAway;

    /// <summary>Lets them come or go. Whoever is all the way there goes away on the nearer side.</summary>
    /// <param name="isLeaving">True to go away.</param>
    /// <param name="middleOfStage">The middle of the stage.</param>
    public void ChooseWay(bool isLeaving, float middleOfStage)
    {
        bool begins = isLeaving && !IsLeaving && Presence.Value > AlmostThere;
        IsFromLeft = begins || Presence.Value == 0f ? Spot.Value < middleOfStage - 1f : IsFromLeft;
        IsLeaving = isLeaving;
    }

    /// <summary>Finds the middle of somebody on their way in or out.</summary>
    /// <param name="blend">How far the picture is from the step before to the last one, from 0 to 1.</param>
    /// <param name="outsideLeft">Where nobody sees them any more on the left side.</param>
    /// <param name="outsideRight">The same on the right side.</param>
    public float FindMiddle(float blend, float outsideLeft, float outsideRight)
    {
        return float.Lerp(IsFromLeft ? outsideLeft : outsideRight, Spot.Get(blend), Math.Clamp(Presence.Get(blend), 0f, 1f));
    }
}
