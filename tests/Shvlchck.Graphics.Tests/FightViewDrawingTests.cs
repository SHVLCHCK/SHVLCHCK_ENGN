// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.FightViews;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws the areas and the boxes of a fight with the real graphics card. One tile is one pixel here.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class FightViewDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const int StepsPerSecond = 60;
    private static readonly Vector2 Slanted = Vector2.Normalize(new Vector2(2f, 1f));

    public static TheoryData<HitArea> Areas =>
    [
        new HitArea(HitAreaShape.Circle, new Vector2(3f, -4f), Vector2.UnitX, Tiles: 15f, TilesWide: 0f, Degrees: 360f),
        new HitArea(HitAreaShape.Slice, new Vector2(-5f, 2f), Slanted, Tiles: 20f, TilesWide: 0f, Degrees: 90f),
        new HitArea(HitAreaShape.Strip, new Vector2(-15f, -8f), Slanted, Tiles: 30f, TilesWide: 10f, Degrees: 0f),
    ];

    [Theory]
    [MemberData(nameof(Areas))]
    public void AnAreaIsPaintedExactlyWhereItHits(HitArea area)
    {
        const float Edge = 1.5f;
        Image before = Draw();
        Frame.Draw(HitAreaPainting.Create(area) with { Detail = 1f, Heat = 1f, LightCover = 1f });
        Image after = Draw();

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Vector2 place = new(x + 0.5f - Middle, Middle - y - 0.5f);
                bool isPainted = before.GetPixel(x, y) != after.GetPixel(x, y);
                Assert.True(isPainted ? Holds(area, place, Edge) : !Holds(area, place, -Edge), $"{place} is painted: {isPainted}.");
            }
        }
    }

    [Fact]
    public void ABoxShowsWhoItIsAndWhetherSomebodyCanBeHit()
    {
        Fight fight = new(StepsPerSecond);
        fight.Add(FightSide.Players, CreateSettings(isClosed: false), null, new Vector2(12f, 12f), new Vector2(-20f, 0f));
        fight.Add(FightSide.Enemies, CreateSettings(isClosed: false), null, new Vector2(12f, 12f), new Vector2(0f, 0f));
        fight.Add(FightSide.Enemies, CreateSettings(isClosed: true), null, new Vector2(12f, 12f), new Vector2(20f, 0f));
        new FightView().Draw(Frame, fight);
        Image picture = Draw();

        Color[] colors = [.. new[] { -20, 0, 20 }.Select(column => picture.GetPixel(Middle + column, Middle - 1))];
        Assert.Equal(3, colors.Distinct().Count());
        Assert.DoesNotContain(picture.GetPixel(0, 0), colors);
    }

    /// <summary>The body of a beetle hurts as long as somebody can touch it, and not anymore when it is beaten or dazed.</summary>
    [Fact]
    public void ABodyWhoseTouchHurtsIsRed()
    {
        FighterSettings beetle = CreateSettings(isClosed: false) with { Touch = new FightTouch { Damage = 1 } };
        Fight fight = new(StepsPerSecond, isSeenFromTheSide: true);
        fight.Add(FightSide.Enemies, beetle, null, new Vector2(12f, 12f), new Vector2(-20f, 0f));
        fight.Add(FightSide.Enemies, CreateSettings(isClosed: false), null, new Vector2(12f, 12f), new Vector2(20f, 0f));
        new FightView().Draw(Frame, fight);
        Image picture = Draw();

        // Inside their boxes, and not at the edges.
        Assert.True(picture.GetPixel(Middle - 20, Middle - 6).Red > picture.GetPixel(Middle + 20, Middle - 6).Red + 0.1f);
    }

    /// <summary>A warning fills, and what hits then has the color of something that hits.</summary>
    [Fact]
    public void AWarningFillsAndThenShowsThatItHits()
    {
        MovePart[] smash =
        [
            new WarnPart { Seconds = 1f },
            new StrikePart { Seconds = 0.5f, Damage = 1, Area = new CircleArea { Tiles = 25f } },
        ];
        MovesFile moves = new() { Moves = new Dictionary<string, IReadOnlyList<MovePart>> { ["smash"] = smash } };
        Fight fight = new(StepsPerSecond);
        Fighter giant = fight.Add(FightSide.Enemies, CreateSettings(isClosed: false), moves, new Vector2(4f, 4f), new Vector2(0f, -2f));
        giant.Wish("smash");

        Color early = DrawAfter(0.2f);
        Color late = DrawAfter(0.7f);
        Color hitting = DrawAfter(0.3f);
        Assert.NotEqual(early, late);
        Assert.NotEqual(late, hitting);
        Assert.True(hitting.Red > 2f * hitting.Green, $"{hitting} is not red.");

        Color DrawAfter(float seconds)
        {
            for (int step = 0; step < seconds * StepsPerSecond; step++)
            {
                fight.BeginStep();
                fight.EndStep();
            }

            StartFrame();
            new FightView().Draw(Frame, fight);
            return Draw().GetPixel(Middle + 15, Middle);
        }
    }

    private static FighterSettings CreateSettings(bool isClosed)
    {
        return new FighterSettings { Health = 3, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false }, BeatenSeconds = 1f, OnlyHitWhenOpen = isClosed };
    }

    /// <param name="area">The area.</param>
    /// <param name="place">The place.</param>
    /// <param name="grown">How much larger the area is on all sides, for the pixels at its edge.</param>
    private static bool Holds(HitArea area, Vector2 place, float grown)
    {
        Vector2 way = place - area.Place;
        float along = Vector2.Dot(way, area.Direction);
        float across = MathF.Abs((way.X * area.Direction.Y) - (way.Y * area.Direction.X));
        float beyondSide = (MathF.Atan2(across, along) - (float.DegreesToRadians(area.Degrees) / 2f)) * way.Length();

        return area.Shape switch
        {
            HitAreaShape.Circle => way.Length() <= area.Tiles + grown,
            HitAreaShape.Slice => way.Length() <= area.Tiles + grown && beyondSide <= grown,
            _ => along >= -grown && along <= area.Tiles + grown && across <= (area.TilesWide / 2f) + grown,
        };
    }
}
