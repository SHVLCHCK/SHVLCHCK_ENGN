// 261227_code
// 261227_documentation
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Telling;

namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>
/// Turns the stage of the story into movement: people come and go, look at whoever speaks, blink and move their mouths. It only follows the
/// story and never changes it.
/// </summary>
internal sealed class StageShow
{
    /// <summary>Not everybody blinks at the same time.</summary>
    private const float BlinkShiftPerPerson = 0.37f;

    private readonly CastFile cast;
    private readonly StageFile file;
    private readonly int stepsPerSecond;
    private readonly List<ShownFigure> figures = [];
    private readonly ShownValue placeBrightness;
    private readonly string[] castNames;
    private long steps;

    public StageShow(CastFile cast, StageFile file, int stepsPerSecond)
    {
        this.cast = cast;
        this.file = file;
        this.stepsPerSecond = stepsPerSecond;
        placeBrightness = new ShownValue(file.SecondsOfPlaceChange, stepsPerSecond);
        castNames = [.. cast.People.Keys.Order(StringComparer.Ordinal)];
    }

    /// <summary>Everybody who can be seen, from the back to the front. Jars are in front.</summary>
    public IReadOnlyList<ShownFigure> Figures => figures;

    /// <summary>The name of the place, or null before the first one.</summary>
    public string? Place { get; private set; }

    /// <summary>How bright the picture is, from 0 for black to 1. A new place begins dark.</summary>
    public ShownValue PlaceBrightness => placeBrightness;

    /// <summary>Follows the stage for one step.</summary>
    /// <param name="stage">The stage.</param>
    /// <param name="speaker">Who speaks, or null.</param>
    /// <param name="mouthOpenness">How open the mouth of the speaker is.</param>
    public void Step(Stage stage, string? speaker, float mouthOpenness)
    {
        steps++;

        if (stage.Place != Place)
        {
            Place = stage.Place;
            placeBrightness.JumpTo(0f);
        }

        placeBrightness.StepTo(1f);
        AddWhoIsNew(stage);

        foreach (ShownFigure figure in figures)
        {
            figure.IsLeaving = !stage.Has(figure.Name);
            figure.Presence.StepTo(figure.IsLeaving ? 0f : 1f);
            figure.Brightness.StepTo(speaker is null || speaker == figure.Name ? 1f : file.BrightnessOfListeners);
            figure.Look.StepTo(FindLook(stage, figure, speaker));
            figure.MouthOpenness = speaker == figure.Name ? mouthOpenness : 0f;
            figure.IsBlinking = IsBlinking(figure.Name);
        }

        foreach (StagePerson person in stage.People)
        {
            figures.First(figure => figure.Name == person.Name).Spot.StepTo(file.FindPlace(person.Spot));
        }

        figures.RemoveAll(figure => figure.IsAway);
    }

    /// <summary>Shows the stage at once, with everybody in their place, because the story jumped there.</summary>
    public void Jump(Stage stage)
    {
        figures.Clear();
        AddWhoIsNew(stage);
        Place = stage.Place;
        placeBrightness.JumpTo(1f);

        foreach (ShownFigure figure in figures)
        {
            figure.Presence.JumpTo(1f);
        }
    }

    private void AddWhoIsNew(Stage stage)
    {
        foreach (StagePerson person in stage.People)
        {
            if (!figures.Any(figure => figure.Name == person.Name))
            {
                figures.Add(new ShownFigure(person.Name, file.FindPlace(person.Spot), file.SecondsBehind, stepsPerSecond));
                figures.Sort(CompareDepth);
            }
        }
    }

    private int CompareDepth(ShownFigure one, ShownFigure other)
    {
        int shapes = cast.People[one.Name].Figure.Shape.CompareTo(cast.People[other.Name].Figure.Shape);
        return shapes != 0 ? shapes : string.CompareOrdinal(one.Name, other.Name);
    }

    /// <summary>A direction counts first. Without one, everybody looks at the speaker, and the speaker at the nearest other one.</summary>
    private float FindLook(Stage stage, ShownFigure figure, string? speaker)
    {
        if (figure.IsLeaving || stage.People.Length < 2)
        {
            return 0f;
        }

        StagePerson own = stage.People.First(person => person.Name == figure.Name);
        string? goal = stage.FindLook(figure.Name) ?? (speaker == figure.Name ? FindNearest(stage, own) : speaker);
        StageSpot? spot = stage.People.Where(person => person.Name == goal).Select(person => (StageSpot?)person.Spot).FirstOrDefault();
        return spot is StageSpot found ? MathF.Sign(file.FindPlace(found) - file.FindPlace(own.Spot)) : 0f;
    }

    private string FindNearest(Stage stage, StagePerson own)
    {
        return stage.People
            .Where(person => person.Name != own.Name)
            .MinBy(person => MathF.Abs(file.FindPlace(person.Spot) - file.FindPlace(own.Spot)))
            .Name;
    }

    private bool IsBlinking(string name)
    {
        float shift = Array.IndexOf(castNames, name) * BlinkShiftPerPerson * file.SecondsBetweenBlinks;
        float seconds = ((float)(steps / (double)stepsPerSecond) + shift) % file.SecondsBetweenBlinks;
        return seconds > file.SecondsBetweenBlinks - file.SecondsOfBlink;
    }
}
