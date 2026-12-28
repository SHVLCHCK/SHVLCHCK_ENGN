// 261228_code
// 261228_documentation
using Shvlchck.Graphics;

namespace Shvlchck.Figures;

/// <summary>Somebody in a <see cref="FigureGroup"/> as the picture shows them. They move softly, while the game changes at once.</summary>
public sealed class ShownFigure
{
    private const float AlmostAway = 0.01f;
    private const float AlmostThere = 0.9f;

    /// <param name="name">Their name.</param>
    /// <param name="movement">Moves the person, or null for something that the game draws.</param>
    /// <param name="spot">Where they stand.</param>
    /// <param name="secondsBehind">How far they are behind when they walk.</param>
    /// <param name="secondsOfLight">How far the light on them is behind.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    internal ShownFigure(string name, FigureMovement? movement, float spot, float secondsBehind, float secondsOfLight, int stepsPerSecond)
    {
        Name = name;
        Movement = movement;
        Spot = new BlendedValue(secondsBehind, stepsPerSecond);
        Presence = new BlendedValue(secondsBehind, stepsPerSecond);
        Brightness = new BlendedValue(secondsOfLight, stepsPerSecond);
        Spot.JumpTo(spot);
        Brightness.JumpTo(1f);
    }

    /// <summary>Gets their name.</summary>
    public string Name { get; }

    /// <summary>Gets how they move, or null for something without a <see cref="FigureFile"/>, which the game draws itself.</summary>
    public FigureMovement? Movement { get; }

    /// <summary>Gets where their middle is when they are all the way there, in the unit of the stage.</summary>
    public BlendedValue Spot { get; }

    /// <summary>Gets how much they are there, from 0 for away to 1. People walk in and out that way.</summary>
    public BlendedValue Presence { get; }

    /// <summary>Gets how bright they are. Who speaks is the brightest, with 1.</summary>
    public BlendedValue Brightness { get; }

    /// <summary>Gets how open the mouth is, from 0 to 1.</summary>
    public float MouthOpenness { get; internal set; }

    /// <summary>Gets the feeling that their face shows, by its name in the <see cref="FacesFile"/>, or null.</summary>
    public string? Feeling { get; internal set; }

    /// <summary>How long the feeling stays when nothing asks for it any more.</summary>
    internal int StepsOfFeeling { get; set; }

    /// <summary>
    /// Gets or sets whether they stay in the picture although they left the group, such as something broken that still lies there. The game
    /// sets it back to false when they can go.
    /// </summary>
    public bool IsHeld { get; set; }

    /// <summary>Gets whether they go away. Such a person is no longer in the group and nobody looks at them.</summary>
    public bool IsLeaving { get; private set; }

    /// <summary>Gets whether they come in and go away on the left side of the picture.</summary>
    public bool IsFromLeft { get; private set; }

    /// <summary>Where they were before the step, for finding out how fast they walk.</summary>
    internal float MiddleBefore { get; set; }

    internal bool IsAway => IsLeaving && Presence.Value < AlmostAway;

    /// <summary>Lets them come or go. Whoever is all the way there goes away on the nearer side.</summary>
    /// <param name="isLeaving">True to go away.</param>
    /// <param name="middleOfStage">The middle of the stage.</param>
    internal void ChooseWay(bool isLeaving, float middleOfStage)
    {
        bool begins = isLeaving && !IsLeaving && Presence.Value > AlmostThere;
        IsFromLeft = begins || Presence.Value == 0f ? Spot.Value < middleOfStage - 1f : IsFromLeft;
        IsLeaving = isLeaving;
    }

    /// <summary>Finds the middle of somebody on their way in or out.</summary>
    /// <param name="blend">How far the picture is from the step before to the last one, from 0 to 1.</param>
    /// <param name="outsideLeft">Where nobody sees them any more on the left side.</param>
    /// <param name="outsideRight">The same on the right side.</param>
    internal float FindMiddle(float blend, float outsideLeft, float outsideRight)
    {
        return float.Lerp(IsFromLeft ? outsideLeft : outsideRight, Spot.Get(blend), Math.Clamp(Presence.Get(blend), 0f, 1f));
    }
}
