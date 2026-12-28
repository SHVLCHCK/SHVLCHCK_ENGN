// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Figures;

/// <summary>
/// Large people who stand beside each other: they come and go, make room, look at whoever speaks, and show what they feel. The game says in
/// every step who is there, and the group moves softly to it.
/// </summary>
/// <remarks>
/// It only decides how everybody moves. Draw each of <see cref="Figures"/> with a <see cref="FigurePicture"/> at
/// <see cref="FindPixel"/>. It knows nothing of stories, scenes or voices, and it makes no garbage while nobody comes or goes.
/// </remarks>
public sealed class FigureGroup
{
    /// <summary>Somebody who is nearer to the middle of the stage than this turns to it only a little.</summary>
    private const float MiddlePart = 0.25f;

    /// <summary>Even to somebody very near, people turn at least this far.</summary>
    private const float LeastTurn = 0.6f;

    private readonly IReadOnlyDictionary<string, FigureMember> members;
    private readonly FacesFile faces;
    private readonly FigureMovementFile movement;
    private readonly FigureStage stage;
    private readonly int stepsPerSecond;
    private readonly List<ShownFigure> figures = [];
    private readonly Comparison<ShownFigure> compareDepth;
    private StandingPlace[] places = new StandingPlace[8];
    private ShownFigure[] standing = new ShownFigure[8];

    /// <summary>
    /// Who speaks or has spoken last, and who did before. So people go on looking at each other while nobody speaks.
    /// </summary>
    private string? lastSpeaker;
    private string? speakerBefore;

    /// <summary>Makes a group with nobody in it.</summary>
    /// <param name="members">Everybody who can ever be in it, by names of your own.</param>
    /// <param name="faces">How they look with each feeling.</param>
    /// <param name="movement">How much and how fast they move.</param>
    /// <param name="stage">Where they stand.</param>
    /// <param name="stepsPerSecond">How often <see cref="Step"/> is called in a second, as in the <c>game.json</c> of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is not even one step in a second, or when the stage has no width.</exception>
    public FigureGroup(
        IReadOnlyDictionary<string, FigureMember> members, FacesFile faces, FigureMovementFile movement, FigureStage stage, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(members);
        ArgumentNullException.ThrowIfNull(faces);
        ArgumentNullException.ThrowIfNull(movement);
        ArgumentNullException.ThrowIfNull(stage);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stage.Width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stage.UnitsPerPixel);
        ArgumentOutOfRangeException.ThrowIfLessThan(stepsPerSecond, 1);
        this.members = members;
        this.faces = faces;
        this.movement = movement;
        this.stage = stage;
        this.stepsPerSecond = stepsPerSecond;
        compareDepth = CompareDepth;
    }

    /// <summary>Gets everybody who can be seen, also on their way out, from the back to the front.</summary>
    public IReadOnlyList<ShownFigure> Figures => figures;

    /// <summary>Gets or sets whether the player wants calm movements: nobody sways, bobs or swings.</summary>
    public bool IsCalm { get; set; }

    /// <summary>Moves everybody for one step. Whoever is new walks in, and whoever is missing walks out.</summary>
    /// <param name="people">Everybody who is there now.</param>
    /// <param name="speech">Who speaks, and how.</param>
    /// <exception cref="ArgumentException">Thrown when somebody is not a member of the group.</exception>
    /// <exception cref="ShvlchckException">Thrown when there is no face for a feeling.</exception>
    public void Step(ReadOnlySpan<FigurePlace> people, in FigureSpeech speech = default)
    {
        Move(people, speech, isAtOnce: false);

        for (int index = figures.Count - 1; index >= 0; index--)
        {
            if (figures[index].IsAway)
            {
                figures.RemoveAt(index);
            }
        }
    }

    /// <summary>Puts everybody in their place at once, such as when a talk begins or the game jumped to another place.</summary>
    /// <param name="people">Everybody who is there now.</param>
    /// <param name="speech">Who speaks, and how.</param>
    /// <exception cref="ArgumentException">Thrown when somebody is not a member of the group.</exception>
    /// <exception cref="ShvlchckException">Thrown when there is no face for a feeling.</exception>
    public void Jump(ReadOnlySpan<FigurePlace> people, in FigureSpeech speech = default)
    {
        figures.Clear();
        lastSpeaker = null;
        speakerBefore = null;
        Move(people, speech, isAtOnce: true);
    }

    /// <summary>
    /// Takes everybody away at once who is not there any more. Use it when the picture changes to another place, where nobody should be seen
    /// walking out.
    /// </summary>
    /// <param name="people">Everybody who is there now.</param>
    public void RemoveAbsent(ReadOnlySpan<FigurePlace> people)
    {
        for (int index = figures.Count - 1; index >= 0; index--)
        {
            if (!TryFind(people, figures[index].Name, out _))
            {
                figures.RemoveAt(index);
            }
        }
    }

    /// <summary>Finds somebody who can be seen, also on their way out.</summary>
    /// <param name="name">Their name. Nobody is found for null.</param>
    /// <returns>The person, or null.</returns>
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

    /// <summary>Finds where to draw somebody, also while they walk in or out. In a wide window they come from farther away.</summary>
    /// <param name="figure">One of <see cref="Figures"/>.</param>
    /// <param name="viewWidth">How wide the picture is that the player sees, in pixels of a person's picture.</param>
    /// <param name="blend">How far the picture is from the step before to the last one, from 0 to 1. Usually it is <c>frame.Blend</c>.</param>
    /// <returns>Their middle, in whole pixels to the right of the middle of the stage.</returns>
    public float FindPixel(ShownFigure figure, float viewWidth, float blend)
    {
        ArgumentNullException.ThrowIfNull(figure);
        float beside = ((viewWidth * stage.UnitsPerPixel) - stage.Width + GetMember(figure.Name).Room) / 2f;
        float middle = figure.FindMiddle(blend, -beside, stage.Width + beside);
        return MathF.Round((middle - (stage.Width / 2f)) / stage.UnitsPerPixel);
    }

    private static bool TryFind(ReadOnlySpan<FigurePlace> people, string name, out FigurePlace found)
    {
        foreach (FigurePlace person in people)
        {
            if (person.Name == name)
            {
                found = person;
                return true;
            }
        }

        found = default;
        return false;
    }

    private static float GetSide(float distance, float fullDistance)
    {
        return MathF.Sign(distance) * float.Lerp(LeastTurn, 1f, MathF.Min(1f, MathF.Abs(distance) / fullDistance));
    }

    private FigureMember GetMember(string name)
    {
        return members.TryGetValue(name, out FigureMember? member) ? member : throw new ArgumentException(
            $"There is nobody with the name '{name}' in the group. These exist: {string.Join(", ", members.Keys.Order(StringComparer.Ordinal))}.");
    }

    private void Move(ReadOnlySpan<FigurePlace> people, in FigureSpeech speech, bool isAtOnce)
    {
        AddWhoIsNew(people);
        RememberSpeaker(speech.Speaker);

        foreach (ShownFigure figure in figures)
        {
            figure.MiddleBefore = FindMiddle(figure);
            figure.ChooseWay(!TryFind(people, figure.Name, out _), stage.Width / 2f);
        }

        ShareRoom(people, isAtOnce);

        foreach (ShownFigure figure in figures)
        {
            bool isSpeaker = speech.Speaker == figure.Name;
            TryFind(people, figure.Name, out FigurePlace place);
            figure.Presence.MoveTo(!figure.IsLeaving || figure.IsHeld ? 1f : 0f, isAtOnce);
            figure.Brightness.MoveTo(speech.Speaker is null || isSpeaker ? 1f : stage.BrightnessOfListeners, isAtOnce);
            figure.MouthOpenness = isSpeaker ? speech.MouthOpenness : 0f;
            ChooseFeeling(figure, place.Feeling ?? (isSpeaker ? speech.Feeling : null));

            if (figure.Movement is FigureMovement person)
            {
                float walked = isAtOnce ? 0f : FindMiddle(figure) - figure.MiddleBefore;
                person.Step(CreateGoal(figure, place.LooksAt, isSpeaker, walked), isAtOnce);
            }
        }
    }

    private FigureGoal CreateGoal(ShownFigure figure, string? looksAt, bool isSpeaker, float walked)
    {
        (float lookX, float lookY) = FindLook(figure, looksAt);
        float fromMiddle = (stage.Width / 2f) - figure.Spot.Value;
        return new FigureGoal(
            figure.Feeling,
            lookX,
            lookY,
            Math.Clamp(fromMiddle / (stage.Width * MiddlePart), -1f, 1f),
            walked * stepsPerSecond / stage.UnitsPerPixel,
            isSpeaker ? figure.MouthOpenness : null,
            IsCalm);
    }

    /// <summary>Finds the middle of somebody on their way in or out, as if the picture were exactly as wide as the stage.</summary>
    private float FindMiddle(ShownFigure figure)
    {
        float room = GetMember(figure.Name).Room;
        return figure.FindMiddle(blend: 1f, -room / 2f, stage.Width + (room / 2f));
    }

    private void AddWhoIsNew(ReadOnlySpan<FigurePlace> people)
    {
        foreach (FigurePlace person in people)
        {
            if (Find(person.Name) is null)
            {
                figures.Add(CreateFigure(person));
                figures.Sort(compareDepth);
            }
        }
    }

    private ShownFigure CreateFigure(in FigurePlace person)
    {
        FigureDelays behind = movement.SecondsBehind;

        // The name gives each their own times to blink, and the same ones each time that the game is played.
        FigureMovement? moving = GetMember(person.Name).Figure is FigureFile figure
            ? new FigureMovement(figure, faces, person.Name, movement, new RandomNumbers(FindSeed(person.Name)), stepsPerSecond)
            : null;
        return new ShownFigure(person.Name, moving, person.Place, behind.Walking, behind.Light, stepsPerSecond);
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
        int depths = GetMember(one.Name).Depth.CompareTo(GetMember(other.Name).Depth);
        return depths != 0 ? depths : string.CompareOrdinal(one.Name, other.Name);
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
            figure.StepsOfFeeling = (int)(movement.Speaking.SecondsOfFeeling * stepsPerSecond);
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

    /// <summary>Lets everybody go to their place, and people beside it when it is too narrow there.</summary>
    private void ShareRoom(ReadOnlySpan<FigurePlace> people, bool isAtOnce)
    {
        int count = 0;

        foreach (ShownFigure figure in figures)
        {
            if (!TryFind(people, figure.Name, out FigurePlace place))
            {
                continue;
            }

            if (figure.Movement is null)
            {
                figure.Spot.MoveTo(place.Place, isAtOnce);
            }
            else
            {
                AddPlace(ref count, figure, new StandingPlace(place.Place, GetMember(figure.Name).Room));
            }
        }

        FigureWalking walking = movement.Walking;
        StandingRoom.Share(places.AsSpan(0, count), walking.Nearness, walking.Margin, stage.Width - walking.Margin);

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
    private (float X, float Y) FindLook(ShownFigure figure, string? looksAt)
    {
        if (figure.IsLeaving)
        {
            return (0f, 0f);
        }

        // Somebody who is alone looks into the picture and not out of it.
        if (FindLookedAt(figure, looksAt) is not ShownFigure other)
        {
            float toMiddle = (stage.Width / 2f) - figure.Spot.Value;
            return (Math.Clamp(toMiddle / stage.Width, -1f, 1f), 0f);
        }

        FigureTurning turning = movement.Turning;
        float x = GetSide(other.Spot.Value - figure.Spot.Value, turning.FullDistance);
        float y = Math.Clamp((FindEyes(other) - FindEyes(figure)) / turning.FullHeight, -1f, 1f);
        return (x, y);
    }

    private float FindEyes(ShownFigure figure)
    {
        FigureMember member = GetMember(figure.Name);
        return member.Figure?.EyesY ?? member.EyesY;
    }

    /// <summary>
    /// What the game says counts first. Without it, everybody looks at the speaker, and the speaker at whoever spoke before, or at the nearest
    /// one.
    /// </summary>
    private ShownFigure? FindLookedAt(ShownFigure figure, string? looksAt)
    {
        if (FindPresent(looksAt) is ShownFigure chosen)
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
