// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Showing;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests the small parts out of which the movement of a person is made.</summary>
public sealed class MovementPartsTests
{
    private const int StepsPerSecond = 60;

    /// <summary>A number that trembles exactly between two pictures must not show both in turn.</summary>
    [Fact]
    public void ANumberBetweenTwoPicturesDoesNotTremble()
    {
        PictureChoice choice = new(CreateFigure());
        choice.MoveTo(FigureValue.HeadTurn, 0f, isAtOnce: true);
        HashSet<int> shown = [];

        for (int step = 0; step < 100; step++)
        {
            // There are five pictures, so 0.25 is half the way from the middle one to the next.
            choice.MoveTo(FigureValue.HeadTurn, step % 2 == 0 ? 0.24f : 0.26f, isAtOnce: false);
            shown.Add(choice.GetStep(FigureValue.HeadTurn));
        }

        Assert.Equal([2], shown);
    }

    [Theory]
    [InlineData(-5f, 0)]
    [InlineData(-1f, 0)]
    [InlineData(0f, 2)]
    [InlineData(1f, 4)]
    [InlineData(5f, 4)]
    public void ANumberOutsideTheRangeShowsTheLastPicture(float number, int expected)
    {
        PictureChoice choice = new(CreateFigure());

        choice.MoveTo(FigureValue.HeadTurn, number, isAtOnce: true);

        Assert.Equal(expected, choice.GetStep(FigureValue.HeadTurn));
    }

    [Fact]
    public void TheLastNumberOfAPartChangesFastest()
    {
        FigureFile figure = CreateFigure();
        PictureChoice choice = new(figure);
        choice.MoveTo(FigureValue.HeadTurn, 1f, isAtOnce: true);
        choice.MoveTo(FigureValue.MouthOpen, 1f, isAtOnce: true);

        Assert.Equal((4 * 3) + 2, choice.FindCombination(figure.Parts[0]));
    }

    /// <summary>A person without a part for a number, such as somebody without ears that move, simply ignores it.</summary>
    [Fact]
    public void ANumberWithoutPicturesChangesNothing()
    {
        PictureChoice choice = new(CreateFigure());

        choice.MoveTo(FigureValue.Ears, 1f, isAtOnce: true);

        Assert.Equal((0, 1), (choice.GetStep(FigureValue.Ears), choice.GetCount(FigureValue.Ears)));
    }

    [Fact]
    public void PeopleBlinkAtUnevenTimesAndNotTogether()
    {
        int[] first = ListBlinks(seed: 1);
        int[] second = ListBlinks(seed: 2);
        int[] pauses = [.. first.Zip(first.Skip(1), (one, next) => next - one)];

        Assert.InRange(first.Length, 60, 400);
        Assert.True(pauses.Distinct().Count() > pauses.Length / 3);
        Assert.True(first.Intersect(second).Count() < first.Length / 4);
    }

    [Fact]
    public void PeopleStepAsideUntilThereIsRoomAndKeepTheirOrder()
    {
        StandingPlace[] places = [new(600f, 200f), new(640f, 200f), new(650f, 200f)];

        StandingRoom.Share(places, nearness: 1f, left: 100f, right: 1180f);

        Assert.InRange(places[1].Place - places[0].Place, 198f, 230f);
        Assert.InRange(places[2].Place - places[1].Place, 198f, 230f);
    }

    [Fact]
    public void WhoeverHasEnoughRoomStaysAndNobodyLeavesThePicture()
    {
        StandingPlace[] free = [new(330f, 200f), new(950f, 200f)];
        StandingPlace[] full = [.. Enumerable.Range(0, 8).Select(index => new StandingPlace(600f + index, 400f))];

        StandingRoom.Share(free, nearness: 1f, left: 100f, right: 1180f);
        StandingRoom.Share(full, nearness: 1f, left: 100f, right: 1180f);

        Assert.Equal([330f, 950f], free.Select(place => place.Place));
        Assert.All(full, place => Assert.InRange(place.Place, 100f, 1180f));
    }

    [Fact]
    public void AFaceIsMadeFromTheUsualOneTheFeelingAndWhatThePersonHasOfTheirOwn()
    {
        FacesFile file = new()
        {
            Usual = new FaceNumbers { Lids = 0.9f, Chin = 1f, Ears = 0.1f },
            Feelings = new Dictionary<string, FaceNumbers> { ["sad"] = new() { Chin = -3f, Ears = -0.5f } },
            People = new Dictionary<string, OwnFaces>
            {
                ["badger"] = new()
                {
                    Usual = new FaceNumbers { Lids = 0.8f, Chin = 2f },
                    Feelings = new Dictionary<string, FaceNumbers> { ["sad"] = new() { Ears = -1f } },
                },
            },
        };

        Face own = new FaceBook(file, "badger").Get("sad");
        Face other = new FaceBook(file, "smith").Get("sad");

        Assert.Equal((0.8f, -3f, -1f), (own.Lids, own.Chin, own.Ears));
        Assert.Equal((0.9f, -3f, -0.5f), (other.Lids, other.Chin, other.Ears));
        Assert.Equal(2f, new FaceBook(file, "badger").Get(null).Chin);
    }

    [Fact]
    public void AFigureFileThatFitsHasNoMistakes()
    {
        Assert.Empty(FigureCheck.FindMistakes(CreateFigure()));
        Assert.Empty(FigureCheck.FindMistakes(CreateFigure(), pictureWidth: 50, pictureHeight: 30));
    }

    [Fact]
    public void AFigureFileThatWasChangedByHandIsReported()
    {
        FigureFile figure = CreateFigure();
        FigurePart part = figure.Parts[0];

        AssertMistake("above the hips", figure with { ShouldersY = 10, HipsY = 20 });
        AssertMistake("more than once", figure with { Values = [.. figure.Values, figure.Values[0]] });
        AssertMistake("needs numbers", figure with { Parts = [part with { Values = [FigureValue.Ears] }] });
        AssertMistake("needs 15 numbers", figure with { Parts = [part with { Cells = [0, 1] }] });
        IEnumerable<string> outside = FigureCheck.FindMistakes(figure, pictureWidth: 50, pictureHeight: 29);
        Assert.Contains(outside, mistake => mistake.Contains("outside", StringComparison.Ordinal));
    }

    private static void AssertMistake(string expected, FigureFile figure)
    {
        Assert.Contains(FigureCheck.FindMistakes(figure), mistake => mistake.Contains(expected, StringComparison.Ordinal));
    }

    private static int[] ListBlinks(int seed)
    {
        Blinking blinking = new(TestFiles.Game.Movement.Blinking, new RandomNumbers(seed), StepsPerSecond);
        List<int> blinks = [];
        float before = 0f;

        for (int step = 0; step < 10 * 60 * StepsPerSecond; step++)
        {
            blinking.Step();

            if (before == 0f && blinking.Closedness > 0f)
            {
                blinks.Add(step);
            }

            before = blinking.Closedness;
        }

        return [.. blinks];
    }

    /// <summary>Makes a small person with one part: five turns of the head, each with three mouths.</summary>
    private static FigureFile CreateFigure()
    {
        return new FigureFile
        {
            Picture = "art/test.png",
            HipsY = 10,
            ShouldersY = 50,
            NeckY = 60,
            EyesY = 80,
            Values =
            [
                new FigureRange { Value = FigureValue.HeadTurn, From = -1f, To = 1f, Count = 5 },
                new FigureRange { Value = FigureValue.MouthOpen, From = 0f, To = 1f, Count = 3 },
            ],
            Parts =
            [
                new FigurePart
                {
                    Name = "head",
                    Follows = FigureAnchor.Head,
                    Cell = new FigureCell { Width = 10, Height = 10, Columns = 5, FirstRow = 0 },
                    Top = 90,
                    Lefts = [0, 0, 0, 0, 0],
                    Values = [FigureValue.HeadTurn, FigureValue.MouthOpen],
                    Cells = [.. Enumerable.Range(0, 15)],
                },
            ],
        };
    }
}
