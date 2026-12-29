// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Goes from one picture to the next, with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class PictureChangeDrawingTests : DrawingTest
{
    private static readonly Color Green = new(0.1f, 0.7f, 0.2f);
    private static readonly Color Blue = new(0.1f, 0.2f, 0.8f);

    private readonly PictureChanger changer;

    public PictureChangeDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        changer = new PictureChanger(Device);
    }

    public static TheoryData<ChangeForm> Forms()
    {
        return [.. Enum.GetValues<ChangeForm>()];
    }

    public override void Dispose()
    {
        changer.Dispose();
        base.Dispose();
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void AChangeGoesFromExactlyTheOldPictureToExactlyTheNewOne(ChangeForm form)
    {
        foreach (Color? between in new Color?[] { null, Color.Black })
        {
            byte[] old = DrawScene(Green).Pixels.ToArray();
            byte[] next = DrawScene(Blue).Pixels.ToArray();
            changer.Start(new ChangeLook(form) { Between = between }, seconds: 1f, new ScreenSize(Size, Size), frame => FillScene(frame, Green));

            Assert.Equal(old, DrawChange(Blue).Pixels.ToArray());
            changer.Step(0.5f);
            Assert.Equal(0.5f, changer.Share);
            byte[] middle = DrawChange(Blue).Pixels.ToArray();
            Assert.NotEqual(old, middle);
            Assert.NotEqual(next, middle);

            changer.Step(0.6f);
            Assert.True(changer.IsOver);
            Assert.Equal(next, DrawChange(Blue).Pixels.ToArray());
        }
    }

    /// <summary>Otherwise the picture would jump at the end.</summary>
    [Theory]
    [MemberData(nameof(Forms))]
    public void JustBeforeTheEndAlmostNothingOfTheOldPictureIsLeft(ChangeForm form)
    {
        Image next = DrawScene(Blue);
        changer.Start(new ChangeLook(form), seconds: 1f, new ScreenSize(Size, Size), frame => FillScene(frame, Green));
        changer.GoTo(0.995f);
        Image almost = DrawChange(Blue);
        int different = 0;

        for (int index = 0; index < Size * Size; index++)
        {
            Color first = next.GetPixel(index % Size, index / Size);
            Color second = almost.GetPixel(index % Size, index / Size);
            different += MathF.Abs(first.Red - second.Red) + MathF.Abs(first.Green - second.Green) + MathF.Abs(first.Blue - second.Blue) > 0.1f ? 1 : 0;
        }

        Assert.InRange(different, 0, Size * Size / 20);
    }

    /// <summary>The editor can hold a change, and a game can end it at once.</summary>
    [Fact]
    public void AChangeCanStandStillAndBeStoppedHalfway()
    {
        byte[] next = DrawScene(Blue).Pixels.ToArray();
        changer.Start(new ChangeLook(ChangeForm.Wipe), seconds: 2f, new ScreenSize(Size, Size), frame => FillScene(frame, Green));
        changer.Step(1f);
        byte[] halfway = DrawChange(Blue).Pixels.ToArray();
        Assert.Equal(halfway, DrawChange(Blue).Pixels.ToArray());

        changer.Stop();
        Assert.True(changer.IsOver);
        Assert.Equal(next, DrawChange(Blue).Pixels.ToArray());
    }

    /// <summary>A player who leaves a menu again at once must not see a jump.</summary>
    [Theory]
    [MemberData(nameof(Forms))]
    public void ANewChangeStartsWithWhatWasSeen(ChangeForm form)
    {
        changer.Start(new ChangeLook(form), seconds: 1f, new ScreenSize(Size, Size), frame => FillScene(frame, Green));
        changer.Step(0.4f);
        Image seen = DrawChange(Blue);

        changer.Start(new ChangeLook(ChangeForm.Circle), seconds: 1f, new ScreenSize(Size, Size), frame =>
        {
            FillScene(frame, Blue);
            changer.Use(frame);
        });

        PictureAssert.AssertAlike(seen, DrawChange(Red), mostDifference: 1);
        changer.Step(1f);
        Assert.Equal(DrawScene(Red).Pixels.ToArray(), DrawChange(Red).Pixels.ToArray());
    }

    [Fact]
    public void TheNewPictureComesFromTheChosenSide()
    {
        changer.Start(
            new ChangeLook(ChangeForm.Wipe) { Side = Vector2.UnitY, EdgeWidth = 0f }, seconds: 1f, new ScreenSize(Size, Size),
            frame => frame.Clear(Green));
        changer.Step(0.5f);
        StartFrame();
        Frame.Clear(Blue);
        changer.Use(Frame);
        Image picture = Draw();

        PictureAssert.AssertColor(Blue, picture, Middle, 4);
        PictureAssert.AssertColor(Green, picture, Middle, Size - 5);
    }

    [Fact]
    public void TextsAndMenusChangeToo()
    {
        changer.Start(new ChangeLook(ChangeForm.Fade), seconds: 1f, new ScreenSize(Size, Size), frame => frame.Clear(Green));
        StartFrame();
        Frame.DrawOnScreen(new Sprite(White) { Position = new Vector3(20f, 20f, 0f), Size = new Vector2(16f), Tint = Red });
        changer.Use(Frame);

        PictureAssert.AssertColor(Green, Draw(), 20, 20);
    }

    /// <summary>Both use pictures of their own, and the change must come last.</summary>
    [Fact]
    public void AChangeWorksTogetherWithLooksAndEffects()
    {
        PictureLooks looks = new() { BigPixels = new BigPixels(1f) { Height = 8 }, CoverScreen = true };
        changer.Start(new ChangeLook(ChangeForm.Fade), seconds: 1f, new ScreenSize(Size, Size), frame => frame.Clear(Green));
        StartFrame();
        Frame.UseEffects(new WorldEffects());
        FillScene(Frame, Blue);
        Frame.UseLooks(looks);
        changer.Use(Frame);

        PictureAssert.AssertPlain(Green, Draw());
    }

    /// <summary>When the window gets another size, the old picture is stretched.</summary>
    [Fact]
    public void TheOldPictureCanHaveAnotherSize()
    {
        changer.Start(new ChangeLook(ChangeForm.Shattering), seconds: 1f, new ScreenSize(20, 90), frame => frame.Clear(Green));
        StartFrame();
        Frame.Clear(Blue);
        changer.Use(Frame);

        PictureAssert.AssertPlain(Green, Draw());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePictureCanChangeItsSize(bool hasSmoothEdges)
    {
        changer.Start(new ChangeLook(ChangeForm.Shattering), seconds: 1f, new ScreenSize(Size, Size), frame => FillScene(frame, Green));
        changer.Step(0.2f);
        AssertThePictureCanChangeItsSize(hasSmoothEdges, () =>
        {
            FillScene(Frame, Blue);
            changer.Use(Frame);
        });
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void AChangeMakesNoGarbage(ChangeForm form)
    {
        StartFrame();
        FillScene(Frame, Blue);
        long without = MeasureGarbage();
        changer.Start(new ChangeLook(form), seconds: 1f, new ScreenSize(Size, Size), frame => FillScene(frame, Green));
        changer.Step(0.5f);
        changer.Use(Frame);

        Assert.Equal(without, MeasureGarbage());
    }

    [Fact]
    public void WrongUseIsFoundAtOnce()
    {
        ScreenSize size = new(Size, Size);
        Assert.ThrowsAny<ArgumentException>(() => changer.Start(new ChangeLook((ChangeForm)50), 1f, size, _ => { }));
        Assert.ThrowsAny<ArgumentException>(() => changer.Start(new ChangeLook(ChangeForm.Fade), 0f, size, _ => { }));
        Assert.ThrowsAny<ArgumentException>(() => changer.Start(new ChangeLook(ChangeForm.Wipe) { Side = Vector2.Zero }, 1f, size, _ => { }));
        Assert.ThrowsAny<ArgumentException>(() => changer.Start(new ChangeLook(ChangeForm.Circle) { Point = new Vector2(2f) }, 1f, size, _ => { }));
        Assert.ThrowsAny<ArgumentException>(() => changer.GoTo(1.5f));
        Assert.ThrowsAny<ArgumentException>(() => changer.Step(-1f));
        Assert.True(changer.IsOver);

        Texture freed = Device.CreateTexture(TestImages.CreatePlain(1, 1, Color.White));
        Frame.UseChange(freed, new ChangeLook(ChangeForm.Fade), 0.5f);
        freed.Dispose();
        Assert.Throws<ObjectDisposedException>(Frame.ThrowIfSomethingWasFreed);
        Assert.Throws<ObjectDisposedException>(() => Frame.UseChange(freed, new ChangeLook(ChangeForm.Fade), 0.5f));
    }

    private void FillScene(Frame frame, Color color)
    {
        frame.UseCamera(new Camera { ViewHeight = Size });
        frame.Clear(color);
        frame.Draw(new Sprite(White) { Position = new Vector3(9f, 5f, 0f), Size = new Vector2(20f, 12f), Tint = Orange });
        frame.DrawOnScreen(new Sprite(White) { Position = new Vector3(12f, 50f, 0f), Size = new Vector2(10f), Tint = Color.White });
    }

    private Image DrawScene(Color color)
    {
        StartFrame();
        FillScene(Frame, color);
        return Draw();
    }

    private Image DrawChange(Color color)
    {
        StartFrame();
        FillScene(Frame, color);
        changer.Use(Frame);
        return Draw();
    }
}
