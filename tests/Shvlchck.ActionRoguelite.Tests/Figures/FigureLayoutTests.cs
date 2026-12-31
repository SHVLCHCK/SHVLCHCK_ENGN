// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Figures.Files;
using Shvlchck.Graphics;

namespace Shvlchck.ActionRoguelite.Tests.Figures;

public sealed class FigureLayoutTests
{
    /// <summary>The pictures of the test figure from the front, the side and the back are this far apart.</summary>
    private const int PixelsBetweenSides = 100;

    /// <summary>The first number is 0 when the figure looks at the viewer, and 90 when it looks to the right side of the picture.</summary>
    [Theory]
    [InlineData(0f, 0, false)]
    [InlineData(40f, 0, false)]
    [InlineData(50f, 1, false)]
    [InlineData(90f, 1, false)]
    [InlineData(-90f, 1, true)]
    [InlineData(180f, 2, false)]
    public void EachPartShowsTheNearestSide(float degrees, int side, bool isFlipped)
    {
        PlacedPart body = Assert.Single(Lay(degrees), part => part.Inside.Region.Width == 12);

        Assert.Equal(side * PixelsBetweenSides, body.Inside.Region.X);
        Assert.Equal(isFlipped, body.Inside.Size.X < 0f);
    }

    /// <summary>From behind, the right hand of a person is on the right side of the picture, and from the front on the left.</summary>
    [Fact]
    public void TheStickStaysInTheSameHand()
    {
        FigureFile file = WithStickOnTheRight();

        Assert.True(FindStick(file, degrees: 0f).Inside.Middle.X < -2f);
        Assert.True(FindStick(file, degrees: 180f).Inside.Middle.X > 2f);
    }

    [Fact]
    public void WhatIsNearerToTheViewerCoversTheRest()
    {
        FigureFile file = WithStickOnTheRight();

        // It looks to the right side of the picture, so its right side is near the viewer. To the left, it is the other way around.
        Assert.Equal(2, Lay(90f, file)[^1].Inside.Region.Width);
        Assert.Equal(2, Lay(-90f, file)[0].Inside.Region.Width);
    }

    [Fact]
    public void OfTwoEquallyNearPartsTheLaterOneCoversTheOther()
    {
        FigurePart body = new() { Picture = "body", On = "body" };
        FigurePart stick = new() { Picture = "stick", On = "body" };

        Assert.Equal([12, 2], Lay(0f, WithParts(body, stick)).Select(part => part.Inside.Region.Width));
        Assert.Equal([2, 12], Lay(0f, WithParts(stick, body)).Select(part => part.Inside.Region.Width));
    }

    [Fact]
    public void AToolIsOnlyThereWhileItIsChosen()
    {
        Assert.Equal(4, Lay(0f).Count);
        Assert.Equal(3, Lay(0f, chosen: "sword").Count);
    }

    [Fact]
    public void SeveralThingsCanBeChosenAtTheSameTime()
    {
        FigurePart stick = new() { Picture = "stick", On = "body", OnlyWith = "stick" };
        FigurePart hat = new() { Picture = "body", On = "body", OnlyWith = "hat" };
        FigureFile file = WithParts(stick, hat);
        FigureSkeleton skeleton = new(file.Build, TestFigure.FileName);
        FigureLayout layout = new(file, skeleton, TestFigure.FileName);
        FigureFrames frames = new(skeleton);

        Assert.Equal(2, layout.Lay(frames, 0f, 0f, ["hat", "stick"]).Length);
        Assert.Equal(1, layout.Lay(frames, 0f, 0f, ["hat"]).Length);
        Assert.Equal(0, layout.Lay(frames, 0f, 0f, []).Length);
    }

    /// <summary>The dark shapes can be saved smaller than the parts, and each of their pixels is then larger in the picture.</summary>
    [Fact]
    public void TheDarkShapesCanBeSavedSmallerThanTheParts()
    {
        PlacedPart usual = Lay(0f)[0];
        PlacedPart smaller = Lay(0f, TestFigure.File with { DarkShapesSmaller = 2 })[0];

        Assert.Equal(usual.Inside.Size, smaller.Inside.Size);
        Assert.Equal(usual.Line.Size * 2f, smaller.Line.Size);
    }

    [Fact]
    public void ALegReachesFromTheHipToTheKnee()
    {
        // From the right side, the knee is a little in front of the hip and five units lower.
        PlacedPiece thigh = Lay(90f, chosen: null)[^1].Inside;

        Assert.Equal(4, thigh.Region.Width);
        Assert.InRange(thigh.Middle.X, -0.1f, 1f);
        Assert.Equal(MathF.Atan2(1f, 5f), thigh.Turn, 0.01f);
    }

    [Fact]
    public void TheGroundIsSeenFromAboveButTheHeadAsItWasDrawn()
    {
        FigureLayout layout = CreateLayout(TestFigure.File);
        Vector3 nearer = Vector3.UnitX * 4f;

        Assert.Equal(-4f * 0.7f, layout.Find(nearer, 0f, groundSlant: 0.7f).OnPicture.Y, 0.001f);
        Assert.Equal(18f, layout.Find(nearer + (Vector3.UnitY * 18f), 0f, groundSlant: 0.7f).OnPicture.Y, 0.001f);
    }

    [Fact]
    public void APictureThatIsTurnedLikeASheetOfPaperStillPointsTheRightWay()
    {
        PartViews views = new(TestFigure.File.Pictures["body"], "body", TestFigure.FileName);
        ViewDirections front = PartViews.GetDirections(0f, 0f);

        // The part leans to its right side, which is the left side of the picture from the front.
        ChosenView view = views.Choose(front.SeenBy(FigureSpace.Turn(new Vector3(0f, -30f, 0f))), isMirrored: false);

        Assert.Equal(0, view.Inside.Region.X);
        Assert.Equal(float.DegreesToRadians(30f), view.Turn, 0.001f);
    }

    [Fact]
    public void AnUnevenPartIsNeverMirrored()
    {
        PartPicture picture = TestFigure.File.Pictures["body"] with { IsUneven = true };
        PartViews views = new(picture, "body", TestFigure.FileName);

        ChosenView view = views.Choose(PartViews.GetDirections(-80f, 0f), isMirrored: false);

        Assert.False(view.IsFlipped);
        Assert.NotEqual(PixelsBetweenSides, view.Inside.Region.X);
    }

    [Fact]
    public void MistakesInThePartsAreNamed()
    {
        AssertMistake("There is no picture 'wing'. There are: leg, body, stick", new() { Picture = "wing", On = "body" });
        AssertMistake("needs either 'on' with a joint, or 'limb' and 'bone'", new() { Picture = "leg" });
        AssertMistake("needs either 'on' with a joint, or 'limb' and 'bone'", new() { Picture = "leg", Limb = "right-leg" });
        AssertMistake("names the limb 'arm', which is missing", new() { Picture = "leg", Limb = "arm", Bone = FigureBone.Lower });
    }

    [Fact]
    public void MistakesInThePicturesAreNamed()
    {
        PartPicture picture = TestFigure.File.Pictures["body"];

        AssertPictureMistake("has no sides", picture with { Sides = [] });
        AssertPictureMistake("two numbers in 'from'", picture with { Sides = [picture.Sides[0] with { From = [0] }] });
        AssertPictureMistake("six numbers each in 'inside' and 'line'", picture with { Sides = [picture.Sides[0] with { Line = [0, 0] }] });
    }

    private static void AssertMistake(string message, FigurePart part)
    {
        FigureSkeletonTests.AssertMistake(message, () => CreateLayout(WithParts(part)));
    }

    private static void AssertPictureMistake(string message, PartPicture picture)
    {
        FigureSkeletonTests.AssertMistake(message, () => new PartViews(picture, "body", TestFigure.FileName));
    }

    private static FigureFile WithParts(params FigurePart[] parts)
    {
        return TestFigure.File with { Build = TestFigure.Build with { Parts = parts } };
    }

    /// <summary>The same figure, but with the stick at its right side.</summary>
    private static FigureFile WithStickOnTheRight()
    {
        Dictionary<string, FigureJoint> joints = new(TestFigure.Build.Joints)
        {
            ["stick"] = new() { At = [0, 15, 6], On = "hand", Group = "upper" },
        };
        return TestFigure.File with { Build = TestFigure.Build with { Joints = joints } };
    }

    private static PlacedPart FindStick(FigureFile file, float degrees)
    {
        return Assert.Single(Lay(degrees, file), part => part.Inside.Region.Width == 2);
    }

    private static List<PlacedPart> Lay(float degrees, FigureFile? file = null, string? chosen = "stick")
    {
        FigureSkeleton skeleton = TestFigure.CreateSkeleton((file ?? TestFigure.File).Build);
        FigureFrames frames = new(skeleton);
        skeleton.Solve(new JointPose[skeleton.JointNames.Count], new Vector3[skeleton.SwingCount], frames);
        return [.. new FigureLayout(file ?? TestFigure.File, skeleton, TestFigure.FileName).Lay(frames, degrees, groundSlant: 0f, chosen is null ? [] : [chosen])];
    }

    private static FigureLayout CreateLayout(FigureFile file)
    {
        return new FigureLayout(file, TestFigure.CreateSkeleton(file.Build), TestFigure.FileName);
    }
}
