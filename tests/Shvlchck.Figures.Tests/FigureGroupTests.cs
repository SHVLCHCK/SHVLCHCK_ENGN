// 261228_code
// 261228_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.Figures.Tests;

/// <summary>Tests how several people stand together, without a story: coming, going, looking and making room.</summary>
public sealed class FigureGroupTests
{
    private const int StepsPerSecond = 60;
    private static readonly FigureStage Stage = new() { Width = 1280f };

    [Fact]
    public void WhoeverIsNoLongerNamedWalksOutAndIsGoneThen()
    {
        FigureGroup group = Create();
        FigurePlace[] both = [new("smith", 330f), new("baker", 950f)];
        group.Jump(both);

        group.Step(both.AsSpan(0, 1));

        Assert.True(group.Find("baker")!.IsLeaving);
        Play(group, both.AsSpan(0, 1).ToArray(), default, seconds: 5f);
        Assert.Null(group.Find("baker"));
        Assert.Equal(["smith"], group.Figures.Select(figure => figure.Name));
    }

    /// <summary>Something can still happen with somebody who left, such as a broken jar that lies there for a moment.</summary>
    [Fact]
    public void WhoeverIsHeldStaysUntilTheyAreLetGo()
    {
        FigureGroup group = Create();
        group.Jump([new("smith", 330f)]);
        ShownFigure smith = group.Find("smith")!;
        smith.IsHeld = true;

        Play(group, [], default, seconds: 5f);
        Assert.Same(smith, group.Find("smith"));

        smith.IsHeld = false;
        Play(group, [], default, seconds: 5f);
        Assert.Null(group.Find("smith"));
    }

    [Fact]
    public void AMemberWithoutAFigureIsOnlyAPlaceToLookAt()
    {
        FigureGroup group = Create();

        group.Jump([new("smith", 330f), new("jar", 640f)], new FigureSpeech("jar"));

        Assert.Null(group.Find("jar")!.Movement);
        FigureMovement smith = group.Find("smith")!.Movement!;
        Assert.InRange(smith.GetPicture(FigureValue.HeadTurn), (smith.GetPictureCount(FigureValue.HeadTurn) / 2) + 1, int.MaxValue);
    }

    [Fact]
    public void TheMouthMovesOnlyOnTheFaceOfWhoSpeaks()
    {
        FigureGroup group = Create();
        FigurePlace[] both = [new("smith", 330f), new("baker", 950f)];
        group.Jump(both);

        Play(group, both, new FigureSpeech("baker", "proud", MouthOpenness: 1f), seconds: 1f);

        Assert.Equal(0, group.Find("smith")!.Movement!.GetPicture(FigureValue.MouthOpen));
        Assert.True(group.Find("baker")!.Movement!.GetPicture(FigureValue.MouthOpen) > 0);
        Assert.Equal("proud", group.Find("baker")!.Feeling);
    }

    [Fact]
    public void AnUnknownNameIsAMistakeOfTheProgram()
    {
        FigureGroup group = Create();

        ArgumentException exception = Assert.Throws<ArgumentException>(() => group.Step([new("tailor", 100f)]));

        Assert.Contains("tailor", exception.Message);
    }

    [Fact]
    public void SeveralPeopleMakeNoGarbage()
    {
        FigureGroup group = Create();
        FigurePlace[] both = [new("smith", 330f, Feeling: "sad"), new("baker", 950f, LooksAt: "smith")];
        group.Jump(both);

        GarbageCheck.AssertMakesNone(() => Play(group, both, new FigureSpeech("baker", null, 0.5f), seconds: 2f));
    }

    private static FigureGroup Create()
    {
        Dictionary<string, FigureMember> members = new()
        {
            ["smith"] = new FigureMember { Figure = TestFigures.All["smith"], Room = 200f },
            ["baker"] = new FigureMember { Figure = TestFigures.All["baker"], Room = 200f },
            ["jar"] = new FigureMember { EyesY = 100f, Depth = 10 },
        };
        return new FigureGroup(members, TestFigures.Faces, TestFigures.Movement, Stage, StepsPerSecond);
    }

    private static void Play(FigureGroup group, FigurePlace[] people, in FigureSpeech speech, float seconds)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            group.Step(people, speech);
        }
    }
}
