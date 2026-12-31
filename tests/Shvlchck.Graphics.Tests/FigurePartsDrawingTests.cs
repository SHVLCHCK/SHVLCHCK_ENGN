// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws figures whose parts are sprites of their own, with the real graphics card. They must look as if they were one picture.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class FigurePartsDrawingTests : DrawingTest
{
    private const int PictureWidth = 16;
    private const int PictureHeight = 12;
    private const float Stretch = 1.5f;

    private static readonly Vector3 Feet = new(3f, 0f, 2f);

    /// <summary>Everything stands on this ground, on which the shadow is seen.</summary>
    private readonly Mesh ground;
    private readonly SpriteSheet whole;
    private readonly SpriteSheet lying;

    public FigurePartsDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        ground = Device.CreateMesh(MeshData.CreateBox(new Vector3(200f, 1f, 200f)));
        whole = new SpriteSheet(Device.CreateTexture(CreatePicture(isLying: false), TextureFilter.Pixelated), pixelsPerUnit: 1f);
        lying = new SpriteSheet(Device.CreateTexture(CreatePicture(isLying: true), TextureFilter.Pixelated), pixelsPerUnit: 1f);
    }

    /// <summary>What can be drawn with a sprite.</summary>
    public enum Look
    {
        Plain,
        Inside,
        Edge,
        Dissolving,
        Frost,
    }

    public override void Dispose()
    {
        ground.Dispose();
        whole.Texture.Dispose();
        lying.Texture.Dispose();
        base.Dispose();
    }

    /// <summary>The light comes from the side, where each part alone would turn to it and tear the shadow apart.</summary>
    [Theory]
    [InlineData(1f, 0f)]
    [InlineData(1f, -1f)]
    [InlineData(-0.3f, -1f)]
    public void TwoHalvesThrowTheShadowOfTheWhole(float lightX, float lightZ)
    {
        StartScene(lightX, lightZ);
        Frame.Draw(CreateUpright(whole) with { Position = Feet + new Vector3(0f, PictureHeight / 2f, 0f) });
        Image expected = Draw();

        StartScene(lightX, lightZ);
        SpriteFigure figure = new(Feet, PictureWidth);
        DrawHalf(figure, isRight: false);
        DrawHalf(figure, isRight: true);

        PictureAssert.AssertAlike(expected, Draw(), mostDifference: 3);
    }

    /// <summary>A sprite that lies in its sheet is turned back first, and only then becomes higher.</summary>
    [Theory]
    [InlineData(Look.Plain)]
    [InlineData(Look.Inside)]
    [InlineData(Look.Edge)]
    [InlineData(Look.Dissolving)]
    [InlineData(Look.Frost)]
    public void ATurnedPartIsStretchedUpright(Look look)
    {
        SpriteFigure figure = new(Feet, PictureWidth);
        Vector3 middle = Feet + new Vector3(0f, PictureHeight * Stretch / 2f, 0f);
        StartScene();
        DrawWith(look, CreateUpright(whole) with { Position = middle, PartOf = figure with { Stretch = Stretch } });
        Image expected = Draw();

        StartScene();
        DrawWith(look, CreateUpright(lying) with { Position = middle, Rotation = MathF.PI / 2f, PartOf = figure with { Stretch = Stretch } });
        PictureAssert.AssertAlike(expected, Draw(), mostDifference: 3);

        if (look == Look.Plain)
        {
            StartScene();
            Frame.Draw(CreateUpright(whole) with { Position = middle, Size = new Vector2(PictureWidth, PictureHeight * Stretch) });
            PictureAssert.AssertAlike(expected, Draw(), mostDifference: 3);
        }
    }

    /// <summary>A person who falls into pieces is as high as before, and each piece turns without changing its shape.</summary>
    [Fact]
    public void AFlyingPieceKeepsItsShape()
    {
        SpriteFigure figure = new(Feet, PictureWidth);
        Vector3 middle = Feet + new Vector3(0f, PictureHeight * Stretch / 2f, 0f);
        BreakPattern pattern = new();
        pattern.Break(BreakMaterial.Glass, new Vector2(PictureWidth, PictureHeight * Stretch), Vector2.Zero, chance: 0.3f, mostPieces: 2);
        BrokenPiece piece = new(pattern, Index: 0)
        {
            Center = middle,
            Rotation = 0.6f,
            Offset = new Vector3(4f, 5f, 0f),
        };
        StartScene();
        Frame.Draw(piece, CreateUpright(whole) with { Position = middle, Size = new Vector2(PictureWidth, PictureHeight * Stretch) });
        Image expected = Draw();

        StartScene();
        Frame.Draw(piece, CreateUpright(lying) with { Position = middle, Rotation = MathF.PI / 2f, PartOf = figure with { Stretch = Stretch } });

        PictureAssert.AssertAlike(expected, Draw(), mostDifference: 3);
    }

    private static Sprite CreateUpright(SpriteSheet sheet)
    {
        return new Sprite(sheet) { Facing = SpriteFacing.Upright, IsLit = true };
    }

    private static Image CreatePicture(bool isLying)
    {
        Image picture = new(isLying ? PictureHeight : PictureWidth, isLying ? PictureWidth : PictureHeight);

        for (int y = 0; y < PictureHeight; y++)
        {
            for (int x = 0; x < PictureWidth; x++)
            {
                bool isEmpty = x > 10 && y < 4;
                Color color = isEmpty ? default : new Color(0.3f + (0.04f * x), 0.9f - (0.06f * y), 0.4f);

                // The top of the picture is at the right side of the one that lies.
                picture.SetPixel(isLying ? PictureHeight - 1 - y : x, isLying ? x : y, color);
            }
        }

        return picture;
    }

    private void StartScene(float lightX = -0.3f, float lightZ = -1f)
    {
        Frame.Begin(blend: 1f, new ScreenSize(Size, Size));
        Frame.UseCamera(new Camera { ViewHeight = Size, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -0.8f) });
        Frame.UseLight(new Light { Direction = new Vector3(lightX, -1f, lightZ), AmbientStrength = 0.3f });
        Frame.Draw(new MeshInstance(ground, White.Texture) { Position = new Vector3(0f, -0.5f, 0f), Tint = Gray });
    }

    private void DrawHalf(SpriteFigure figure, bool isRight)
    {
        const int Half = PictureWidth / 2;
        float side = isRight ? Half / 2f : -Half / 2f;

        Frame.Draw(CreateUpright(whole) with
        {
            Region = new PixelRegion(isRight ? Half : 0, 0, Half, PictureHeight),
            Position = Feet + new Vector3(side, PictureHeight / 2f, 0f),
            PartOf = figure,
        });
    }

    private void DrawWith(Look look, Sprite sprite)
    {
        MixedPattern clouds = new(PatternForm.Clouds) { Repeat = 0.15f };
        Color green = new(0f, 1f, 0f);

        switch (look)
        {
            case Look.Inside:
                Frame.Draw(new Silhouette(green), sprite);
                break;

            case Look.Edge:
                Frame.Draw(new Silhouette(green) { Part = SilhouettePart.Edge, Width = 2f }, sprite);
                break;

            case Look.Dissolving:
                Frame.Draw(new Guise(GuiseForm.Dissolved) { Share = 0.5f, Pattern = clouds, Reach = 9f, Center = Feet }, sprite);
                break;

            case Look.Frost:
                Frame.Draw(new Silhouette(green) { Pattern = new SilhouettePattern(clouds) { Center = Feet, Reach = 9f } }, sprite);
                break;

            default:
                Frame.Draw(sprite);
                break;
        }
    }
}
