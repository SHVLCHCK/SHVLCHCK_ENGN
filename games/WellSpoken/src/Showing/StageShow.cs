// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Telling;

namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>
/// Turns the stage of the story into movement: people come and go, make room for each other, look at whoever speaks, and show what they
/// feel. It only follows the story and never changes it.
/// </summary>
internal sealed class StageShow
{
    /// <summary>Somebody who is nearer to the middle of the stage than this turns to it only a little.</summary>
    private const float MiddlePart = 0.25f;

    /// <summary>Even to somebody very near, people turn at least this far.</summary>
    private const float LeastTurn = 0.6f;

    /// <summary>The eyes of a jar are at this part of its height. People look at them.</summary>
    private const float JarEyesPart = 0.6f;

    private readonly GameFiles files;
    private readonly int stepsPerSecond;
    private readonly List<ShownFigure> figures = [];
    private readonly Comparison<ShownFigure> compareDepth;
    private StandingPlace[] places = new StandingPlace[8];
    private ShownFigure[] standing = new ShownFigure[8];

    /// <summary>
    /// Who speaks or has spoken last, and who did before. So people go on looking at each other while the story only tells something.
    /// </summary>
    private string? lastSpeaker;
    private string? speakerBefore;

    public StageShow(GameFiles files, int stepsPerSecond)
    {
        this.files = files;
        this.stepsPerSecond = stepsPerSecond;
        PlaceBrightness = new ShownValue(files.Stage.SecondsOfPlaceChange, stepsPerSecond);
        compareDepth = CompareDepth;
    }

    /// <summary>Everybody who can be seen, from the back to the front. Jars are in front.</summary>
    public IReadOnlyList<ShownFigure> Figures => figures;

    /// <summary>The name of the place, or null before the first one.</summary>
    public string? Place { get; private set; }

    /// <summary>How bright the picture is, from 0 for black to 1. A new place begins dark.</summary>
    public ShownValue PlaceBrightness { get; }

    /// <summary>Whether the player wants calm movements: nobody sways, bobs or swings.</summary>
    public bool IsCalm { get; set; }

    /// <summary>Follows the stage for one step.</summary>
    /// <param name="stage">The stage.</param>
    /// <param name="speech">Who speaks, and how.</param>
    public void Step(Stage stage, in Speech speech)
    {
        if (stage.Place != Place)
        {
            Place = stage.Place;
            PlaceBrightness.JumpTo(0f);

            // Whoever did not come along is not seen walking away through another place.
            RemoveWhoLeft(stage);
        }

        PlaceBrightness.StepTo(1f);
        Move(stage, speech, isAtOnce: false);
        RemoveWhoIsAway();
    }

    /// <summary>Shows the stage at once, with everybody in their place, because the story jumped there.</summary>
    /// <param name="stage">The stage.</param>
    /// <param name="speech">Who speaks, and how.</param>
    public void Jump(Stage stage, in Speech speech)
    {
        figures.Clear();
        lastSpeaker = null;
        speakerBefore = null;
        Place = stage.Place;
        PlaceBrightness.JumpTo(1f);
        Move(stage, speech, isAtOnce: true);
    }

    /// <summary>Finds somebody who can be seen, also on their way out.</summary>
    public ShownFigure? Find(string? name)
    {
        foreach (ShownFigure figure in figures)
        {
            if (figure.Name == name)
            {
                return figure;
            }
        }

        return null;
    }

    private static float GetSide(float distance, float fullDistance)
    {
        return MathF.Sign(distance) * float.Lerp(LeastTurn, 1f, MathF.Min(1f, MathF.Abs(distance) / fullDistance));
    }

    private void Move(Stage stage, in Speech speech, bool isAtOnce)
    {
        AddWhoIsNew(stage);
        RememberSpeaker(speech.Speaker);

        foreach (ShownFigure figure in figures)
        {
            figure.MiddleBefore = FindMiddle(figure);
            figure.ChooseWay(!stage.Has(figure.Name), files.Stage.DesignWidth / 2f);
        }

        ShareRoom(stage, isAtOnce);

        foreach (ShownFigure figure in figures)
        {
            bool isSpeaker = speech.Speaker == figure.Name;
            figure.Presence.MoveTo(figure.IsLeaving ? 0f : 1f, isAtOnce);
            figure.Brightness.MoveTo(speech.Speaker is null || isSpeaker ? 1f : files.Stage.BrightnessOfListeners, isAtOnce);
            figure.MouthOpenness = isSpeaker ? speech.MouthOpenness : 0f;
            ChooseFeeling(figure, stage.FindFeeling(figure.Name) ?? (isSpeaker ? speech.Feeling : null));

            if (figure.Person is PersonMovement person)
            {
                float walked = isAtOnce ? 0f : FindMiddle(figure) - figure.MiddleBefore;
                person.Step(CreateGoal(stage, figure, isSpeaker, walked), isAtOnce);
            }
        }
    }

    private PersonGoal CreateGoal(Stage stage, ShownFigure figure, bool isSpeaker, float walked)
    {
        (float lookX, float lookY) = FindLook(stage, figure);
        float fromMiddle = (files.Stage.DesignWidth / 2f) - figure.Spot.Value;
        return new PersonGoal(
            figure.Feeling,
            lookX,
            lookY,
            Math.Clamp(fromMiddle / (files.Stage.DesignWidth * MiddlePart), -1f, 1f),
            walked * stepsPerSecond / files.Stage.UnitsPerPixel,
            isSpeaker ? figure.MouthOpenness : null,
            IsCalm);
    }

    /// <summary>Finds the middle of somebody on their way in or out, as if the picture were exactly as wide as the design.</summary>
    private float FindMiddle(ShownFigure figure)
    {
        float room = files.Cast.People[figure.Name].Person?.Room ?? 0f;
        return figure.FindMiddle(blend: 1f, -room / 2f, files.Stage.DesignWidth + (room / 2f));
    }

    private void AddWhoIsNew(Stage stage)
    {
        foreach (StagePerson person in stage.People)
        {
            if (Find(person.Name) is null)
            {
                figures.Add(CreateFigure(person));
                figures.Sort(compareDepth);
            }
        }
    }

    private ShownFigure CreateFigure(StagePerson person)
    {
        SecondsBehind behind = files.Movement.SecondsBehind;
        PersonMovement? movement = null;

        if (files.Figures.TryGetValue(person.Name, out FigureFile? figure))
        {
            // The name gives each their own times to blink, and the same ones each time that the story is told.
            RandomNumbers random = new(FindSeed(person.Name));
            movement = new PersonMovement(figure, new FaceBook(files.Faces, person.Name), files.Movement, random, stepsPerSecond);
        }

        return new ShownFigure(
            person.Name, movement, files.Stage.FindPlace(person.Spot), behind.Walking, behind.Light, stepsPerSecond);
    }

    private static int FindSeed(string name)
    {
        int seed = 0;

        foreach (char letter in name)
        {
            seed = unchecked((seed * 31) + letter);
        }

        return seed;
    }

    private int CompareDepth(ShownFigure one, ShownFigure other)
    {
        // Jars are in front.
        int kinds = (one.Person is null).CompareTo(other.Person is null);
        int depths = GetDepth(one).CompareTo(GetDepth(other));
        return kinds != 0 ? kinds : depths != 0 ? depths : string.CompareOrdinal(one.Name, other.Name);
    }

    private int GetDepth(ShownFigure figure)
    {
        return files.Cast.People[figure.Name].Person?.Depth ?? 0;
    }

    private void RemoveWhoLeft(Stage stage)
    {
        for (int index = figures.Count - 1; index >= 0; index--)
        {
            if (!stage.Has(figures[index].Name))
            {
                figures.RemoveAt(index);
            }
        }
    }

    private void RemoveWhoIsAway()
    {
        for (int index = figures.Count - 1; index >= 0; index--)
        {
            if (figures[index].IsAway)
            {
                figures.RemoveAt(index);
            }
        }
    }

    private void RememberSpeaker(string? speaker)
    {
        if (speaker is not null && speaker != lastSpeaker)
        {
            speakerBefore = lastSpeaker;
            lastSpeaker = speaker;
        }
    }

    private void ChooseFeeling(ShownFigure figure, string? feeling)
    {
        if (feeling is not null)
        {
            figure.Feeling = feeling;
            figure.StepsOfFeeling = (int)(files.Movement.Speaking.SecondsOfFeeling * stepsPerSecond);
        }
        else if (figure.StepsOfFeeling > 0)
        {
            figure.StepsOfFeeling--;
        }
        else
        {
            figure.Feeling = null;
        }
    }

    /// <summary>Lets everybody go to their spot, and people beside it when it is too narrow there.</summary>
    private void ShareRoom(Stage stage, bool isAtOnce)
    {
        int count = 0;

        foreach (ShownFigure figure in figures)
        {
            if (stage.TryFind(figure.Name, out StagePerson person))
            {
                float spot = files.Stage.FindPlace(person.Spot);

                if (figure.Person is null)
                {
                    figure.Spot.MoveTo(spot, isAtOnce);
                }
                else
                {
                    AddPlace(ref count, figure, new StandingPlace(spot, files.Cast.People[figure.Name].Person!.Room));
                }
            }
        }

        WalkingNumbers walking = files.Movement.Walking;
        StandingRoom.Share(places.AsSpan(0, count), walking.Nearness, walking.Margin, files.Stage.DesignWidth - walking.Margin);

        for (int index = 0; index < count; index++)
        {
            standing[index].Spot.MoveTo(places[index].Place, isAtOnce || standing[index].Presence.Value == 0f);
        }
    }

    /// <summary>Puts somebody into the row, which goes from left to right.</summary>
    private void AddPlace(ref int count, ShownFigure figure, StandingPlace place)
    {
        if (count == places.Length)
        {
            Array.Resize(ref places, count * 2);
            Array.Resize(ref standing, count * 2);
        }

        int index = count;

        while (index > 0 && places[index - 1].Place > place.Place)
        {
            places[index] = places[index - 1];
            standing[index] = standing[index - 1];
            index--;
        }

        places[index] = place;
        standing[index] = figure;
        count++;
    }

    /// <summary>Finds where somebody looks, from -1 to 1 in both directions.</summary>
    private (float X, float Y) FindLook(Stage stage, ShownFigure figure)
    {
        if (figure.IsLeaving)
        {
            return (0f, 0f);
        }

        // Somebody who is alone looks into the picture and not out of it.
        if (FindLookedAt(stage, figure) is not ShownFigure other)
        {
            float toMiddle = (files.Stage.DesignWidth / 2f) - figure.Spot.Value;
            return (Math.Clamp(toMiddle / files.Stage.DesignWidth, -1f, 1f), 0f);
        }

        TurningNumbers turning = files.Movement.Turning;
        float x = GetSide(other.Spot.Value - figure.Spot.Value, turning.FullDistance);
        float y = Math.Clamp((FindEyes(other) - FindEyes(figure)) / turning.FullHeight, -1f, 1f);
        return (x, y);
    }

    private float FindEyes(ShownFigure figure)
    {
        return files.Figures.TryGetValue(figure.Name, out FigureFile? pictures)
            ? pictures.EyesY
            : files.Cast.People[figure.Name].Jar!.Height * JarEyesPart / files.Stage.UnitsPerPixel;
    }

    /// <summary>
    /// A direction counts first. Without one, everybody looks at the speaker, and the speaker at whoever spoke before, or at the nearest one.
    /// </summary>
    private ShownFigure? FindLookedAt(Stage stage, ShownFigure figure)
    {
        if (stage.FindLook(figure.Name) is string directed && FindPresent(directed) is ShownFigure chosen)
        {
            return chosen;
        }

        string? usual = lastSpeaker == figure.Name ? speakerBefore : lastSpeaker;
        return FindPresent(usual) ?? FindNearest(figure);
    }

    private ShownFigure? FindPresent(string? name)
    {
        return Find(name) is { IsLeaving: false } figure ? figure : null;
    }

    private ShownFigure? FindNearest(ShownFigure figure)
    {
        ShownFigure? nearest = null;
        float least = float.MaxValue;

        foreach (ShownFigure other in figures)
        {
            float distance = MathF.Abs(other.Spot.Value - figure.Spot.Value);

            if (other != figure && !other.IsLeaving && distance < least)
            {
                nearest = other;
                least = distance;
            }
        }

        return nearest;
    }
}
