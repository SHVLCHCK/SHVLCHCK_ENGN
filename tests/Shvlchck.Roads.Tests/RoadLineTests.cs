// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Roads.Tests;

public sealed class RoadLineTests
{
    private static readonly RoadLine Rectangle = new(RoadPlans.Rectangle.Points, pieceLength: 2f);

    /// <summary>Four straights, each 40 meters shorter than the way between the points, and one whole circle.</summary>
    [Fact]
    public void TheLengthIsThatOfTheStraightsAndTheCorners()
    {
        Assert.Equal(600f - (8f * 20f) + (2f * MathF.PI * 20f), Rectangle.Length, 0.001f);
    }

    [Fact]
    public void ThePlacesAreEvenlySpacedAllTheWayAround()
    {
        for (int index = 0; index < Rectangle.Places.Count; index++)
        {
            RoadPlace place = Rectangle.Places[index];
            RoadPlace next = Rectangle.Places[(index + 1) % Rectangle.Places.Count];

            // In a corner, the straight line between them is a little shorter than the way.
            Assert.InRange(Vector3.Distance(place.Middle, next.Middle), Rectangle.PieceLength * 0.999f, Rectangle.PieceLength * 1.001f);
        }
    }

    [Fact]
    public void WhatStandsOnTheRoadPointsAheadAndUpwardWithIt()
    {
        RoadPoint[] points = [.. RoadPlans.Rectangle.Points.Select(point => point with { Height = point.Z * -0.1f })];
        RoadLine line = new(points, pieceLength: 2f);
        float distance = line.FindNearest(new Vector3(0f, 0f, -50f)).Place.Distance;

        Vector3 forward = Vector3.Transform(-Vector3.UnitZ, line.GetRotation(distance));

        RoadPlace before = line.GetPlace(distance - 1f);
        RoadPlace after = line.GetPlace(distance + 1f);
        Assert.True(forward.Y > 0.05f);
        AssertClose(Vector3.Normalize(after.Middle - before.Middle), forward);
    }

    [Fact]
    public void AStraightIsStraightAndACornerIsRound()
    {
        // The middle of the first corner is 10 pi meters long. Then the road goes to the far side.
        float cornerLength = 10f * MathF.PI;
        RoadPlace onStraight = Rectangle.GetPlace(cornerLength + 30f);
        AssertClose(new Vector3(0f, 0f, -50f), onStraight.Middle);
        AssertClose(-Vector3.UnitZ, onStraight.Forward);
        AssertClose(Vector3.UnitX, onStraight.ToRight);

        for (float distance = 0f; distance <= cornerLength; distance += 1f)
        {
            Assert.Equal(20f, Vector3.Distance(new Vector3(20f, 0f, -20f), Rectangle.GetPlace(distance).Middle), 0.001f);
        }
    }

    [Fact]
    public void APointIsInTheMiddleOfItsCorner()
    {
        Vector3 middle = Rectangle.GetPlace(Rectangle.PointDistances[1]).Middle;

        float outward = 20f / MathF.Sqrt(2f);
        AssertClose(new Vector3(20f - outward, 0f, -80f - outward), middle);
    }

    [Fact]
    public void ACornerToTheLeftTurnsToTheLeft()
    {
        RoadPoint[] points = [.. RoadPlans.Rectangle.Points.Reverse()];
        RoadLine line = new(points, pieceLength: 2f);

        for (int index = 0; index < line.Places.Count; index++)
        {
            Vector3 forward = line.Places[index].Forward;
            Vector3 next = line.Places[(index + 1) % line.Places.Count].Forward;
            Assert.True(Vector3.Dot(next, line.Places[index].ToRight) < 0.0001f, $"It turns to the right after {forward}.");
        }
    }

    /// <summary>Many points in a row, such as those of a street on a map, become one smooth curve.</summary>
    [Fact]
    public void PointsWithoutARadiusMakeASmoothCurve()
    {
        RoadPoint[] points =
        [
            .. Enumerable.Range(0, 24).Select(number => (Angle: number * MathF.Tau / 24f, Radius: 80f + (number % 3 * 4f)))
                .Select(place => RoadPlans.Point(
                    null, MathF.Cos(place.Angle) * place.Radius, MathF.Sin(place.Angle) * place.Radius, radius: null)),
        ];
        RoadLine line = new(points, pieceLength: 1f);

        for (int index = 0; index < line.Places.Count; index++)
        {
            Vector3 next = line.Places[(index + 1) % line.Places.Count].Forward;
            Assert.True(Vector3.Dot(line.Places[index].Forward, next) > 0.995f, $"There is a sharp bend at {line.Places[index].Middle}.");
        }
    }

    /// <summary>A curve that swings past its points would add hills and dips that nobody asked for.</summary>
    [Fact]
    public void HeightsAndWidthsStayBetweenThoseOfTheirPoints()
    {
        float[] heights = [0f, 5f, 5f, 1f];
        RoadPoint[] points =
        [
            .. RoadPlans.Rectangle.Points.Zip(heights, (point, height) => point with { Height = height, Width = 10f + height }),
        ];
        RoadLine line = new(points, pieceLength: 1f);

        for (int index = 0; index < points.Length; index++)
        {
            (float from, float to) = (line.PointDistances[index], line.PointDistances[(index + 1) % points.Length]);
            (float first, float second) = (heights[index], heights[(index + 1) % points.Length]);
            Assert.Equal(first, line.GetPlace(from).Middle.Y, 0.001f);
            Assert.Equal((10f + first) / 2f, line.GetPlace(from).HalfWidth, 0.001f);

            for (float ahead = 0f; ahead < line.GetWayAhead(from, to); ahead += 1f)
            {
                float height = line.GetPlace(from + ahead).Middle.Y;
                Assert.InRange(height, MathF.Min(first, second) - 0.001f, MathF.Max(first, second) + 0.001f);
            }
        }
    }

    [Fact]
    public void DistancesGoAroundInBothDirections()
    {
        RoadPlace place = Rectangle.GetPlace(50f);

        AssertClose(place.Middle, Rectangle.GetPlace(50f + Rectangle.Length).Middle);
        AssertClose(place.Middle, Rectangle.GetPlace(50f - Rectangle.Length).Middle);
        Assert.Equal(30f, Rectangle.GetWayAhead(Rectangle.Length - 10f, 20f), 0.001f);
    }

    [Theory]
    [InlineData(3.3f, 4f)]
    [InlineData(77.7f, -3f)]
    [InlineData(250.1f, 0f)]
    [InlineData(565f, 5f)]
    public void TheNearestPlaceIsFoundFromBothSides(float distance, float toRight)
    {
        RoadPlace place = Rectangle.GetPlace(distance);

        RoadPosition found = Rectangle.FindNearest(place.Middle + (place.ToRight * toRight) + (Vector3.UnitY * 3f));

        Assert.Equal(distance, found.Place.Distance, 0.1f);
        Assert.Equal(toRight, found.ToRight, 0.05f);
        Assert.True(found.IsOnRoad);
    }

    [Fact]
    public void BesideTheRoadIsNotOnIt()
    {
        Assert.False(Rectangle.FindNearest(new Vector3(-5.5f, 0f, -50f)).IsOnRoad);
        Assert.True(Rectangle.FindNearest(new Vector3(-4.5f, 0f, -50f)).IsOnRoad);
    }

    private static void AssertClose(Vector3 expected, Vector3 actual)
    {
        Assert.True(Vector3.Distance(expected, actual) < 0.001f, $"It is {actual} and not {expected}.");
    }
}
