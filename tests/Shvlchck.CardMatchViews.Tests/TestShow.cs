// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardMatchViews.Tests;

/// <summary>A match with its show, as side 0 sees it.</summary>
internal sealed class TestShow : IMatchTable, IDisposable
{
    public const int StepsPerSecond = 60;
    private const float PlaceWidth = 20f;

    public static readonly CardSize Size = new() { Width = 1f, Height = 1.4f, Thickness = 0.02f };

    private static readonly CardMovementSettings Motion = new()
    {
        SecondsBehind = 0.05f,
        FlySeconds = 0.08f,
        Hop = 0.2f,
        PauseSeconds = 0.05f,
        MostPauseSeconds = 0.4f,
        CarrySeconds = 0.03f,
        CarryHeight = 1.5f,
        CarryTilt = 15f,
        LeanDegrees = 2f,
        MostLeanDegrees = 20f,
        PointedLift = 0.2f,
        ChosenLift = 0.4f,
        CalmShare = 0.4f,
    };

    private readonly Font font;

    public TestShow(CardMatch match, MatchEffects effects, GraphicsDevice graphics, MatchSounds? sounds = null)
    {
        font = LoadFont(graphics);
        Match = match;
        Shown = match.CreateShownMatch(side: 0);
        Movement = CreateMovement(Shown.View);
        Show = new MatchShow(Shown, Movement, Size, effects, this, graphics, font, StepsPerSecond, sounds);
    }

    public CardMatch Match { get; }

    public ShownMatch Shown { get; }

    public CardMovement Movement { get; }

    public MatchShow Show { get; }

    /// <summary>Makes cards that lie at once where they belong, to compare them with those that were shown.</summary>
    public static CardMovement CreateMovement(MatchView view)
    {
        return new CardMovement(view.Cards, [.. view.Places.All.Select((_, place) => CreateSpread(place))], Size, Motion, StepsPerSecond);
    }

    /// <summary>Lets steps pass until something is so.</summary>
    /// <returns>How many steps it took.</returns>
    public int StepUntil(Func<bool> isDone, int most = 3000)
    {
        for (int step = 0; step < most; step++)
        {
            if (isDone())
            {
                return step;
            }

            Show.Step();
        }

        Assert.Fail($"It did not happen in {most} steps.");
        return most;
    }

    /// <summary>Lets steps pass until everything was shown and every card lies still.</summary>
    public int StepUntilQuiet()
    {
        return StepUntil(() => !Show.IsShowing && !Movement.IsMoving);
    }

    public Vector3 FindPlayer(int side)
    {
        return new Vector3(-8f, 0f, side == 0 ? 6f : -6f);
    }

    public Vector3 FindShard(int side, int index)
    {
        return new Vector3(index, 0f, side == 0 ? 7f : -7f);
    }

    public Vector3 FindPile(int place)
    {
        return CreateSpread(place).GetPose(0, 1, Size).Position;
    }

    public Vector3 FindMiddle()
    {
        return Vector3.Zero;
    }

    public string? GetGrade(PrintedCard card)
    {
        return card.Name == "giant" ? "rare" : null;
    }

    public void DrawCard(Frame frame, MatchCard card, Pose pose)
    {
    }

    public void Dispose()
    {
        Show.Dispose();
        Shown.Dispose();
        font.Dispose();
    }

    private static Font LoadFont(GraphicsDevice graphics)
    {
        using GameData data = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "games", "Starter", "src", "data"));
        return Font.Load(data, "fonts/plain.json", graphics);
    }

    /// <summary>Every place has a row of its own.</summary>
    private static CardSpread CreateSpread(int place)
    {
        return new CardSpread { X = 0f, Y = 0f, Z = 4f * (place - 7), Scale = 1f, Spacing = 1.1f, MostWidth = PlaceWidth, Fan = 0f, Tilt = 0f };
    }
}
