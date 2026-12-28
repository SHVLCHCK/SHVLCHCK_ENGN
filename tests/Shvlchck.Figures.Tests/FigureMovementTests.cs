// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Figures.Tests;

/// <summary>Tests how one person moves, with the real pictures, faces and numbers.</summary>
public sealed class FigureMovementTests
{
    private const int StepsPerSecond = 60;
    private static readonly FigureGoal Waiting = new(null, LookX: 1f, LookY: 0f, ToMiddle: 1f, WalkSpeed: 0f, MouthOpenness: null, IsCalm: false);

    public static TheoryData<string> People => [.. TestFigures.All.Keys];

    /// <summary>Everything about them changes again and again, often before the last change is over.</summary>
    [Theory]
    [MemberData(nameof(People))]
    public void NoChangeSkipsAPicture(string name)
    {
        FigureMovement person = Create(name);
        RandomNumbers random = new(seed: 5);
        string?[] feelings = [null, .. TestFigures.Faces.Feelings.Keys];
        FigureGoal goal = Waiting;
        person.Step(goal, isAtOnce: true);
        int[] before = ListPictures(person);
        HashSet<(int Value, int Picture)> seen = [];

        for (int step = 0; step < 6000; step++)
        {
            if (random.NextBool(0.05f))
            {
                goal = new FigureGoal(
                    random.Pick(feelings),
                    random.NextFloat(-1f, 1f),
                    random.NextFloat(-1f, 1f),
                    random.NextFloat(-1f, 1f),
                    random.NextBool() ? random.NextFloat(-300f, 300f) : 0f,
                    random.NextBool() ? random.NextFloat() : null,
                    IsCalm: random.NextBool(0.2f));
            }

            person.Step(goal, isAtOnce: false);
            int[] now = ListPictures(person);

            for (int value = 0; value < now.Length; value++)
            {
                Assert.InRange(now[value] - before[value], -1, 1);
                seen.Add((value, now[value]));
            }

            before = now;
        }

        // The mouth alone has more than four shapes while somebody speaks.
        Assert.True(seen.Count(picture => picture.Value == (int)FigureValue.MouthOpen) >= 4);
    }

    [Theory]
    [MemberData(nameof(People))]
    public void EveryFeelingLooksDifferent(string name)
    {
        string[] looks = [.. TestFigures.Faces.Feelings.Keys.Append(null).Select(feeling =>
        {
            FigureMovement person = Create(name);
            person.Step(Waiting with { Feeling = feeling }, isAtOnce: true);

            // Without the lids, which could be in the middle of a blink.
            IEnumerable<int> pictures = ListPictures(person).Where((_, value) => value != (int)FigureValue.Lids);
            return string.Join(' ', pictures) + $" {person.BrowLift.Value} {person.Chin.Value} {person.GetShoulders(1f):0}";
        })];

        Assert.Distinct(looks);
    }

    [Fact]
    public void AMouthClosesSoonAfterTheLastWord()
    {
        FigureMovement person = Create("heroine");
        Play(person, Waiting with { MouthOpenness = 1f }, seconds: 1f);
        Assert.Equal(person.GetPictureCount(FigureValue.MouthOpen) - 1, person.GetPicture(FigureValue.MouthOpen));

        Play(person, Waiting, seconds: 0.15f);

        Assert.Equal(0, person.GetPicture(FigureValue.MouthOpen));
    }

    /// <summary>The eyes are the quickest, then the head, then the body, so that it looks like a decision and not like a turning statue.</summary>
    [Fact]
    public void TheEyesGoFirstAndTheBodyComesLast()
    {
        FigureMovement person = Create("smith");
        FigureGoal left = Waiting with { LookX = -1f, ToMiddle = 0f };
        FigureGoal right = Waiting with { ToMiddle = 0f };
        person.Step(left, isAtOnce: true);
        int[] start = ListPictures(person);
        int[] firstChanges = new int[start.Length];

        for (int step = 1; step <= 120; step++)
        {
            person.Step(right, isAtOnce: false);
            int[] now = ListPictures(person);

            for (int value = 0; value < now.Length; value++)
            {
                firstChanges[value] = firstChanges[value] == 0 && now[value] != start[value] ? step : firstChanges[value];
            }
        }

        Assert.InRange(firstChanges[(int)FigureValue.LookX], 1, firstChanges[(int)FigureValue.HeadTurn]);
        Assert.InRange(firstChanges[(int)FigureValue.HeadTurn], 1, firstChanges[(int)FigureValue.BodyTurn] - 1);
    }

    /// <summary>The hair hangs back while somebody walks, and swings to the other side when they stop.</summary>
    [Fact]
    public void TheHairFollowsLater()
    {
        FigureMovement person = Create("heroine");
        int middle = person.GetPictureCount(FigureValue.HairSwing) / 2;
        person.Step(Waiting, isAtOnce: true);
        Assert.Equal(middle, person.GetPicture(FigureValue.HairSwing));

        Play(person, Waiting with { WalkSpeed = 200f }, seconds: 1f);
        Assert.InRange(person.GetPicture(FigureValue.HairSwing), 0, middle - 1);

        int furthest = 0;

        for (int step = 0; step < StepsPerSecond; step++)
        {
            person.Step(Waiting, isAtOnce: false);
            furthest = Math.Max(furthest, person.GetPicture(FigureValue.HairSwing));
        }

        Assert.InRange(furthest, middle + 1, person.GetPictureCount(FigureValue.HairSwing));
    }

    /// <summary>The pictures end at the lower edge of the window, so the feet may only go below it.</summary>
    [Fact]
    public void NobodyFliesWhileTheyWalk()
    {
        FigureMovement person = Create("baker");
        float lowest = 0f;

        for (int step = 0; step < 2 * StepsPerSecond; step++)
        {
            person.Step(Waiting with { WalkSpeed = 200f }, isAtOnce: false);
            Assert.InRange(person.GetWalkingLift(1f), -10f, 0f);
            lowest = MathF.Min(lowest, person.GetWalkingLift(1f));
        }

        Assert.True(lowest < -1f);
    }

    [Fact]
    public void WithCalmMovementsNobodySwaysBobsOrSwings()
    {
        FigureMovement person = Create("heroine");
        FigureGoal calm = Waiting with { WalkSpeed = 200f, IsCalm = true };
        person.Step(calm, isAtOnce: true);
        int middle = person.GetPictureCount(FigureValue.HairSwing) / 2;

        for (int step = 0; step < 30 * StepsPerSecond; step++)
        {
            person.Step(calm, isAtOnce: false);
            Assert.Equal(0f, person.GetWalkingLift(1f));
            Assert.Equal(0f, person.GetLean(1f), tolerance: 0.001f);
            Assert.Equal(middle, person.GetPicture(FigureValue.HairSwing));
        }
    }

    [Fact]
    public void MovingMakesNoGarbage()
    {
        FigureMovement person = Create("badger");

        GarbageCheck.AssertMakesNone(() =>
        {
            Play(person, Waiting with { Feeling = "touched", MouthOpenness = 0.5f }, seconds: 5f);
            Play(person, Waiting with { WalkSpeed = 100f }, seconds: 5f);
        });
    }

    private static FigureMovement Create(string name)
    {
        return new FigureMovement(TestFigures.All[name], TestFigures.Faces, name, TestFigures.Movement, new RandomNumbers(seed: 1), StepsPerSecond);
    }

    private static void Play(FigureMovement person, in FigureGoal goal, float seconds)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            person.Step(goal, isAtOnce: false);
        }
    }

    private static int[] ListPictures(FigureMovement person)
    {
        return [.. Enum.GetValues<FigureValue>().Select(person.GetPicture)];
    }
}
