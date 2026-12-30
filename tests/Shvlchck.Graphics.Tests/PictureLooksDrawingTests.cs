// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Changes how the whole picture looks, with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class PictureLooksDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    /// <summary>A change of the brightness by a tenth, there and back, counts as a flash.</summary>
    private const float ChangeOfFlash = 0.1f;

    /// <summary>All looks, each with the given strength.</summary>
    private static readonly Dictionary<string, Action<PictureLooks, float>> AllLooks = new()
    {
        ["rain"] = (looks, strength) => looks.Rain = new RainOnLens(strength),
        ["frost"] = (looks, strength) => looks.Frost = new FrostOnLens(strength),
        ["fisheye"] = (looks, strength) => looks.Fisheye = new FisheyeLens(strength),
        ["fringes"] = (looks, strength) => looks.Fringes = new ColorFringes(strength),
        ["pixels"] = (looks, strength) => looks.BigPixels = new BigPixels(strength) { Height = 8 },
        ["night"] = (looks, strength) => looks.NightVision = new NightVision(strength),
        ["danger"] = (looks, strength) => looks.Danger = new DangerAtEdges(strength),
        ["film"] = (looks, strength) => looks.Film = new OldFilm(strength),
        ["signal"] = (looks, strength) => looks.Signal = new BrokenSignal(strength),
        ["tv"] = (looks, strength) => looks.Tv = new OldTv(strength),
    };

    public static TheoryData<string> Names()
    {
        return [.. AllLooks.Keys];
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ALookChangesThePictureOnlyWithStrength(string name)
    {
        DrawWorld();
        byte[] plain = Draw().Pixels.ToArray();
        PictureLooks looks = new() { Seconds = 1.3f };

        AllLooks[name](looks, 0f);
        Frame.UseLooks(looks);
        Assert.Null(Frame.VisibleLooks);
        Assert.Equal(plain, Draw().Pixels.ToArray());

        AllLooks[name](looks, 1f);
        Frame.UseLooks(looks);
        Assert.NotEqual(plain, Draw().Pixels.ToArray());
    }

    /// <summary>A look fades in from the plain picture, so nothing jumps.</summary>
    [Theory]
    [MemberData(nameof(Names))]
    public void AWeakLookChangesLittle(string name)
    {
        DrawWorld();
        Image plain = Draw();
        PictureLooks looks = new() { Seconds = 1.3f };
        AllLooks[name](looks, 0.01f);
        Frame.UseLooks(looks);

        Assert.InRange(FindAverageDifference(plain, Draw()), 0f, 0.03f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TextsAndMenusChangeOnlyWhenTheGameWantsIt(bool coversScreen)
    {
        PictureLooks looks = new() { CoverScreen = coversScreen, Seconds = 1.3f };

        foreach (Action<PictureLooks, float> add in AllLooks.Values)
        {
            add(looks, 1f);
        }

        Frame.DrawOnScreen(new Sprite(White) { Position = new Vector3(20f, 20f, 0f), Size = new Vector2(16f), Tint = Orange });
        Frame.UseLooks(looks);
        Color menu = Draw().GetPixel(20, 20);

        if (coversScreen)
        {
            Assert.NotEqual(Draw(hasSmoothEdges: false).GetPixel(20, 20), Orange);
        }
        else
        {
            PictureAssert.AssertColor(Orange, Draw(), 20, 20);
            Assert.Equal(menu, Draw().GetPixel(20, 20));
        }
    }

    /// <summary>The order is fixed, so it makes no difference in which one a game sets them.</summary>
    [Fact]
    public void TheOrderInWhichAGameSetsThemMakesNoDifference()
    {
        byte[][] pictures = new byte[2][];

        for (int round = 0; round < 2; round++)
        {
            StartFrame();
            DrawWorld();
            PictureLooks looks = new() { Seconds = 0.8f };

            foreach (Action<PictureLooks, float> add in round == 0 ? AllLooks.Values : AllLooks.Values.Reverse())
            {
                add(looks, 0.6f);
            }

            Frame.UseLooks(looks);
            pictures[round] = Draw().Pixels.ToArray();
        }

        Assert.Equal(pictures[0], pictures[1]);
    }

    [Fact]
    public void BigPixelsHaveOneColorEach()
    {
        DrawWorld();
        Frame.UseLooks(new PictureLooks { BigPixels = new BigPixels(1f) { Height = 16 } });
        Image picture = Draw();

        for (int index = 0; index < Size * Size; index++)
        {
            int x = index % Size;
            int y = index / Size;
            Assert.Equal(picture.GetPixel(x - (x % 4), y - (y % 4)), picture.GetPixel(x, y));
        }
    }

    [Fact]
    public void StepsOfColorLeaveOnlyAFewColors()
    {
        DrawWorld();
        Frame.UseLooks(new PictureLooks { BigPixels = new BigPixels(1f) { Height = 32, ColorSteps = 2 } });
        Image picture = Draw();

        for (int index = 0; index < Size * Size; index++)
        {
            Color color = picture.GetPixel(index % Size, index / Size);
            Assert.True(color.Red is 0f or 1f && color.Green is 0f or 1f && color.Blue is 0f or 1f, $"{color} has something between.");
        }
    }

    [Fact]
    public void AFisheyeKeepsTheCornersAndMakesTheMiddleLarger()
    {
        DrawSprite(Orange, Vector3.Zero, size: 16f);
        DrawSprite(Red, new Vector3(-Middle, Middle, 0f), size: 6f);
        Frame.UseLooks(new PictureLooks { Fisheye = new FisheyeLens(1f) });
        Image picture = Draw();

        PictureAssert.AssertColor(Orange, picture, Middle + 14, Middle);
        PictureAssert.AssertColor(Red, picture, 0, 0);
    }

    [Fact]
    public void FringesAreAtTheEdgeAndNotInTheMiddle()
    {
        Frame.Clear(Color.Black);
        DrawSprite(Color.White, Vector3.Zero, size: 8f);
        DrawSprite(Color.White, new Vector3(-27f, 0f, 0f), size: 6f);
        Frame.UseLooks(new PictureLooks { Fringes = new ColorFringes(1f) });
        Image picture = Draw();

        Assert.True(HasColor(picture, 0, 12));
        Assert.False(HasColor(picture, Middle - 8, Middle + 8));
    }

    [Fact]
    public void DangerLeavesTheMiddleFree()
    {
        DrawWorld();
        Image plain = Draw();
        Frame.UseLooks(new PictureLooks { Danger = new DangerAtEdges(1f) { Reach = 0.4f } });
        Image picture = Draw();

        PictureAssert.AssertColor(plain.GetPixel(Middle, Middle), picture, Middle, Middle);
        Assert.True(picture.GetPixel(1, 1).Green < 0.3f);
    }

    /// <summary>More than three flashes in one second are dangerous for some people. A game can keep a look for as long as it likes.</summary>
    [Theory]
    [MemberData(nameof(Names))]
    public void NoLookFlashesMoreThanThreeTimesInOneSecond(string name)
    {
        const int PicturesInOneSecond = 60;
        DrawWorld();
        PictureLooks looks = new() { Chance = 0.3f };
        AllLooks[name](looks, 1f);

        if (name == "danger")
        {
            looks.Danger = new DangerAtEdges(1f) { Beats = 2f, BeatStrength = 1f, Reach = 1f };
        }

        // Each quarter of the picture is looked at alone, and three seconds are enough to see every moment of the changes.
        float[][] brightness = [.. Enumerable.Range(0, 4).Select(_ => new float[PicturesInOneSecond * 3])];

        for (int number = 0; number < PicturesInOneSecond * 3; number++)
        {
            looks.Seconds = number / (float)PicturesInOneSecond;
            Frame.UseLooks(looks);
            Image picture = Draw();

            for (int quarter = 0; quarter < 4; quarter++)
            {
                brightness[quarter][number] = FindBrightness(picture, quarter % 2 * Middle, quarter / 2 * Middle);
            }
        }

        foreach (float[] quarter in brightness)
        {
            Assert.InRange(CountMostChangesInOneSecond(quarter, PicturesInOneSecond), 0, 6);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePictureCanChangeItsSize(bool hasSmoothEdges)
    {
        AssertThePictureCanChangeItsSize(hasSmoothEdges, () =>
        {
            DrawWorld();
            PictureLooks looks = new() { Seconds = 0.4f };

            foreach (Action<PictureLooks, float> add in AllLooks.Values)
            {
                add(looks, 0.5f);
            }

            Frame.UseLooks(looks);
        });
    }

    [Fact]
    public void LooksMakeNoGarbage()
    {
        DrawWorld();
        long without = MeasureGarbage();
        PictureLooks looks = new() { Seconds = 1f };

        foreach (Action<PictureLooks, float> add in AllLooks.Values)
        {
            add(looks, 1f);
        }

        Frame.UseLooks(looks);
        Assert.Equal(without, MeasureGarbage());
        long before = GC.GetAllocatedBytesForCurrentThread();
        Frame.UseLooks(looks);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void WrongNumbersAreFoundAtOnce()
    {
        PictureLooks[] wrong =
        [
            new() { Rain = new RainOnLens(2f) },
            new() { Rain = new RainOnLens(1f) { Size = 0f } },
            new() { Frost = new FrostOnLens(-1f) },
            new() { Fisheye = new FisheyeLens(float.NaN) },
            new() { BigPixels = new BigPixels(1f) { Height = 4 } },
            new() { BigPixels = new BigPixels(1f) { ColorSteps = 1 } },
            new() { Danger = new DangerAtEdges(1f) { Beats = 3f } },
            new() { Tv = new OldTv(1f) { LineCount = 5 } },
        ];

        foreach (PictureLooks looks in wrong)
        {
            Assert.ThrowsAny<ArgumentException>(() => Frame.UseLooks(looks));
        }

        Assert.ThrowsAny<ArgumentException>(() => new PictureLooks { Seconds = float.NaN });
        Assert.ThrowsAny<ArgumentException>(() => new PictureLooks { Chance = 2f });
    }

    private static bool HasColor(Image picture, int firstX, int lastX)
    {
        for (int x = firstX; x <= lastX; x++)
        {
            Color color = picture.GetPixel(x, Middle);

            if (MathF.Abs(color.Red - color.Blue) > 0.1f)
            {
                return true;
            }
        }

        return false;
    }

    private static float FindBrightness(Image picture, int left, int top)
    {
        float sum = 0f;

        for (int index = 0; index < Middle * Middle; index++)
        {
            Color color = picture.GetPixel(left + (index % Middle), top + (index / Middle));
            sum += (ToLinear(color.Red) * 0.2126f) + (ToLinear(color.Green) * 0.7152f) + (ToLinear(color.Blue) * 0.0722f);
        }

        return sum / (Middle * Middle);
    }

    /// <summary>Counts how many times it gets clearly brighter or darker. Two of these make one flash.</summary>
    private static int CountMostChangesInOneSecond(float[] brightness, int picturesInOneSecond)
    {
        List<int> changes = [];
        float extreme = brightness[0];
        int direction = 0;

        for (int number = 1; number < brightness.Length; number++)
        {
            float change = brightness[number] - extreme;

            if (MathF.Abs(change) >= ChangeOfFlash && Math.Sign(change) != direction)
            {
                direction = Math.Sign(change);
                changes.Add(number);
                extreme = brightness[number];
            }
            else if (Math.Sign(change) == direction)
            {
                extreme = brightness[number];
            }
        }

        return changes.Count == 0 ? 0 : changes.Max(first => changes.Count(other => other >= first && other < first + picturesInOneSecond));
    }

    private static float FindAverageDifference(Image first, Image second)
    {
        double sum = 0.0;

        for (int index = 0; index < first.Pixels.Length; index++)
        {
            sum += Math.Abs(first.Pixels[index] - second.Pixels[index]);
        }

        return (float)(sum / first.Pixels.Length / 255.0);
    }

    private void DrawWorld()
    {
        Frame.Clear(new Color(0.75f, 0.8f, 0.85f));

        for (int index = 0; index < 16; index++)
        {
            Vector3 place = new((((index % 4) - 1.5f) * 16f) + 1f, ((index / 4) - 1.5f) * 16f, 0f);
            DrawSprite(index % 3 == 0 ? Red : index % 3 == 1 ? Orange : Gray, place, size: 7f);
        }
    }
}
