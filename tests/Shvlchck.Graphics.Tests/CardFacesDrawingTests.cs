// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardFaces;
using Shvlchck.CardFaces.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws cards with the real graphics card, and looks at single pixels.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class CardFacesDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const int Height = 140;
    private const int Width = 120;

    private static readonly Camera Camera = new() { ViewHeight = Height };

    private readonly TestFaces files = new();

    public override void Dispose()
    {
        files.Dispose();
        base.Dispose();
    }

    [Fact]
    public void AGroupAndAGradeChangeTheColorsAndAPictureFillsItsWindow()
    {
        using CardPainter painter = files.Load(Device);
        using Texture texture = CreatePicture();

        Color sea = Draw(painter, texture, new CardFaceContent("Wave") { Group = "sea" }).GetPixel(13, 110);
        Color rare = Draw(painter, texture, new CardFaceContent("Wave") { Group = "sea", Grade = "rare" }).GetPixel(13, 110);
        Color window = Draw(painter, texture, new CardFaceContent("Wave") { Group = "sea" }).GetPixel(60, 40);

        Assert.True(sea.Blue > sea.Red, $"It is {sea}.");
        Assert.True(rare.Red > rare.Blue, $"It is {rare}.");
        Assert.Equal(Orange.Red, window.Red, 0.02f);
    }

    [Fact]
    public void AMarkIsSeenAroundTheCard()
    {
        using CardPainter painter = files.Load(Device);
        CardFaceContent content = new("Wave") { Group = "sea" };

        Assert.Equal(Color.Black, Draw(painter, texture: null, content).GetPixel(8, 70));
        Assert.True(Draw(painter, texture: null, content, now => now with { Marks = ["chosen"] }).GetPixel(8, 70).Red > 0.3f);
    }

    [Fact]
    public void AChangedNumberHasAnotherColor()
    {
        using CardPainter painter = files.Load(Device);
        CardFaceContent content = new("Wave") { Group = "sea", Health = 8 };

        Assert.False(HasRed(Draw(painter, texture: null, content)));
        Assert.True(HasRed(Draw(painter, texture: null, content, now => now with { Health = new CardNumber(3, CardNumberState.Damaged) })));

        static bool HasRed(Image picture)
        {
            return Enumerable.Range(75, 30).Any(x => Enumerable.Range(105, 30).Any(y => picture.GetPixel(x, y) is { Red: > 0.8f, Green: < 0.3f, Blue: < 0.3f }));
        }
    }

    /// <summary>Cards come one after the other into the picture, so no number of the lower one may shine through the upper one.</summary>
    [Fact]
    public void ACardCoversAllPartsOfTheCardBelowIt()
    {
        using CardPainter painter = files.Load(Device);
        using Texture texture = CreatePicture();
        CardFace lower = painter.Create("small", new CardFaceContent("Wave") { Group = "sea", Health = 8 });
        CardFace upper = painter.Create("small", new CardFaceContent("Wind") { Group = "sky" });

        Image alone = Draw(frame => painter.Draw(frame, upper, Stand(texture, 0.01f)));
        Image both = Draw(frame =>
        {
            painter.Draw(frame, upper, Stand(texture, 0.01f));
            painter.Draw(frame, lower, Stand(texture, 0f));
        });

        // At the rounded and softened edge the lower card may be seen, but nowhere else.
        for (int y = 5; y < Height - 5; y += 3)
        {
            for (int x = 15; x < Width - 15; x += 3)
            {
                Assert.Equal(alone.GetPixel(x, y).Red, both.GetPixel(x, y).Red, 0.02f);
            }
        }
    }

    /// <summary>A card with its shadow on a lying table, seen from straight above, is the same picture as on an upright table.</summary>
    [Fact]
    public void AnUprightTableLooksLikeALyingOne()
    {
        using CardPainter painter = files.Load(Device);
        CardFace face = painter.Create("small", new CardFaceContent("Wave") { Group = "sea", Health = 8 });
        Pose card = new(new Vector3(4f, 3f, 6f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.1f), Scale: 0.8f);
        CardFaceNow now = new(card, Width: 100f) { LightPlace = new Vector3(-20f, 60f, -20f) };
        Camera fromAbove = new() { ViewHeight = Height, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2f) };

        Image lying = Draw(frame => DrawWithShadow(frame, fromAbove));
        painter.IsTableUpright = true;
        Image upright = Draw(frame => DrawWithShadow(frame, Camera));

        PictureAssert.AssertAlike(lying, upright, mostDifference: 3);
        Assert.NotEqual(Color.Black, upright.GetPixel(64, 76));

        void DrawWithShadow(Frame frame, Camera camera)
        {
            frame.UseCamera(camera);
            painter.DrawShadow(frame, face, now);
            painter.Draw(frame, face, now with { Layer = 1 });
        }
    }

    [Fact]
    public void ACardWithoutChangesMakesNoGarbage()
    {
        using CardPainter painter = files.Load(Device);
        CardFace face = painter.Create("small", new CardFaceContent("Wave") { Group = "sea", Health = 8 });
        Frame frame = new(Device);
        CardFaceNow now = Stand(texture: null, 0f) with { Marks = ["chosen"] };

        GarbageCheck.AssertMakesNone(() =>
        {
            StartCardFrame(frame);
            painter.Draw(frame, face, now);
        });
    }

    private static CardFaceNow Stand(Texture? texture, float nearer)
    {
        return new CardFaceNow(CardPainter.StandUp(new Vector3(0f, 0f, nearer)), Width: 100f) { Picture = texture is null ? null : new LivingPicture(texture, Vector2.One) };
    }

    private static void StartCardFrame(Frame frame)
    {
        frame.Begin(blend: 1f, new ScreenSize(Width, Height));
        frame.UseCamera(Camera);
    }

    private Image Draw(CardPainter painter, Texture? texture, CardFaceContent content, Func<CardFaceNow, CardFaceNow>? change = null)
    {
        CardFace face = painter.Create("small", content);
        CardFaceNow now = Stand(texture, 0f);
        return Draw(frame => painter.Draw(frame, face, change?.Invoke(now) ?? now));
    }

    private Image Draw(Action<Frame> draw)
    {
        Frame frame = new(Device);
        StartCardFrame(frame);
        draw(frame);
        using ImageRenderer renderer = new(Device, new ScreenSize(Width, Height));
        return renderer.Draw(frame);
    }

    private Texture CreatePicture()
    {
        return Device.CreateTexture(TestImages.CreatePlain(4, 4, Orange));
    }
}
