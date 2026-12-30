// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights.Tests;

/// <summary>The areas of attacks, compared with a slow and simple calculation, and at their edges.</summary>
public sealed class AreaTests
{
    private static readonly Rectangle Attacker = Rectangle.OfBody(new Vector2(0f, -0.5f), new Vector2(1f, 1f));

    public static TheoryData<FightArea> AllShapes { get; } =
    [
        new CircleArea { Tiles = 1.7f },
        new SliceArea { Tiles = 2f, Degrees = 40f },
        new SliceArea { Tiles = 2f, Degrees = 90f, TilesBehind = 0.3f },
        new SliceArea { Tiles = 1.5f, Degrees = 180f, TilesBehind = 0.15f },
        new SliceArea { Tiles = 1.5f, Degrees = 270f },
        new SliceArea { Tiles = 1.5f, Degrees = 360f },
        new StripArea { Tiles = 3f, TilesWide = 0.5f },
        new BoxArea { Tiles = 2f, TilesHigh = 0.6f, TilesUp = 0.2f },
        new BodyArea { TilesAround = 0.25f },
    ];

    [Theory]
    [MemberData(nameof(AllShapes))]
    public void AnAreaReachesExactlyWhatItCovers(FightArea area)
    {
        Random random = new(4);
        int reachedCount = 0;

        for (int attempt = 0; attempt < 1500; attempt++)
        {
            double angle = random.NextDouble() * Math.Tau;
            Vector2 aim = new((float)Math.Cos(angle), (float)Math.Sin(angle));
            Vector2 feet = new((random.NextSingle() * 8f) - 4f, (random.NextSingle() * 8f) - 4f);
            Rectangle target = Rectangle.OfBody(feet, new Vector2(0.2f + random.NextSingle(), 0.2f + random.NextSingle()));

            bool isReached = AreaCheck.Reaches(area, 0f, Attacker, aim, target);
            bool isReachedClearly = HasPlaceInside(area, aim, target, margin: 0.03);
            bool isAlmostReached = HasPlaceInside(area, aim, target, margin: -0.03);

            Assert.True(isReached || !isReachedClearly, $"{area} with aim {aim} should reach {target}.");
            Assert.True(!isReached || isAlmostReached, $"{area} with aim {aim} should not reach {target}.");
            Assert.True(!isReached || AreaCheck.FindBounds(area, 0f, Attacker, aim).Overlaps(target), "The bounds are too small.");
            reachedCount += isReached ? 1 : 0;
        }

        Assert.InRange(reachedCount, 20, 1400);
    }

    [Fact]
    public void ACircleReachesWhoeverTouchesItsEdge()
    {
        CircleArea circle = new() { Tiles = 2f };

        Assert.True(Reaches(circle, Vector2.UnitX, new Vector2(2.5f, -0.5f)));
        Assert.False(Reaches(circle, Vector2.UnitX, new Vector2(2.51f, -0.5f)));
    }

    [Fact]
    public void ABoxLooksOnlyToTheSides()
    {
        BoxArea box = new() { Tiles = 2f, TilesHigh = 0.5f };

        Assert.True(Reaches(box, Vector2.UnitX, new Vector2(2f, -0.5f)));
        Assert.False(Reaches(box, Vector2.UnitX, new Vector2(-2f, -0.5f)));
        Assert.True(Reaches(box, new Vector2(-0.6f, 0.8f), new Vector2(-2f, -0.5f)));
        Assert.True(Reaches(box, Vector2.UnitY, new Vector2(2f, -0.5f)));
    }

    [Fact]
    public void SomebodyAtTheSamePlaceIsReachedByEveryShape()
    {
        foreach (FightArea area in AllShapes.Select(row => row.Data))
        {
            Assert.True(Reaches(area, new Vector2(0.6f, 0.8f), new Vector2(0f, -0.5f)), area.ToString());
        }
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    [InlineData(35f)]
    [InlineData(45f)]
    [InlineData(90f)]
    [InlineData(135f)]
    [InlineData(180f)]
    public void DirectionsAreAsExactAsThoseOfTheSystem(float degrees)
    {
        Vector2 direction = AreaCheck.GetDirection(degrees);

        Assert.Equal(Math.Cos(degrees * Math.PI / 180.0), direction.X, 6);
        Assert.Equal(Math.Sin(degrees * Math.PI / 180.0), direction.Y, 6);
    }

    private static bool Reaches(FightArea area, Vector2 aim, Vector2 feetOfTarget)
    {
        return AreaCheck.Reaches(area, 0f, Attacker, aim, Rectangle.OfBody(feetOfTarget, new Vector2(1f, 1f)));
    }

    /// <summary>Looks at many places of the body, one after the other.</summary>
    private static bool HasPlaceInside(FightArea area, Vector2 aim, Rectangle target, double margin)
    {
        const int Places = 40;

        for (int column = 0; column <= Places; column++)
        {
            for (int row = 0; row <= Places; row++)
            {
                double x = double.Lerp(target.Lowest.X, target.Highest.X, (double)column / Places);
                double y = double.Lerp(target.Lowest.Y, target.Highest.Y, (double)row / Places);

                if (IsInside(area, aim, x, y, margin))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The middle of the attacker is at 0. With a margin above 0 the area is smaller, and below 0 larger.</summary>
    private static bool IsInside(FightArea area, Vector2 aim, double x, double y, double margin)
    {
        double along = (x * aim.X) + (y * aim.Y);
        double across = (y * aim.X) - (x * aim.Y);

        switch (area)
        {
            case CircleArea circle:
                return Math.Sqrt((x * x) + (y * y)) <= circle.Tiles - margin;

            case SliceArea slice:
                double behind = slice.TilesBehind ?? 0f;
                double fromTip = Math.Sqrt(((along + behind) * (along + behind)) + (across * across));
                double angle = Math.Abs(Math.Atan2(across, along + behind)) * 180.0 / Math.PI;
                double distanceInside = angle <= slice.Degrees / 2.0
                    ? fromTip * Math.Sin(Math.Min((slice.Degrees / 2.0) - angle, 90.0) * Math.PI / 180.0)
                    : -fromTip * Math.Sin(Math.Min(angle - (slice.Degrees / 2.0), 90.0) * Math.PI / 180.0);
                return fromTip <= slice.Tiles + behind - margin && (distanceInside >= margin || slice.Degrees >= 360f);

            case StripArea strip:
                return along >= margin && along <= strip.Tiles - margin && Math.Abs(across) <= (strip.TilesWide / 2.0) - margin;

            case BoxArea box:
                double ahead = aim.X < 0f ? -x : x;
                double up = y + 0.5 - (box.TilesUp ?? 0f);
                return ahead >= margin && ahead <= box.Tiles - margin && up >= margin && up <= box.TilesHigh - margin;

            case BodyArea body:
                double reach = 0.5 + (body.TilesAround ?? 0f) - margin;
                return Math.Abs(x) <= reach && Math.Abs(y) <= reach;

            default:
                throw new ArgumentOutOfRangeException(nameof(area));
        }
    }
}
