// 261231_code
// 261231_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

public sealed class SpriteTests
{
    private readonly SpriteSheet sheet = new(FakeGraphics.CreateTexture(width: 200, height: 100), pixelsPerUnit: 50f);

    [Fact]
    public void TheSizeComesFromThePixelsAndTheScaleOfTheSheet()
    {
        Assert.Equal(new Vector2(4f, 2f), SpriteInstance.Create(new Sprite(sheet)).Size);
        Assert.Equal(
            new Vector2(1f, 0.5f), SpriteInstance.Create(new Sprite(sheet) { Region = new PixelRegion(0, 0, 50, 25) }).Size);
    }

    [Fact]
    public void SomethingThatStandsIsAsHighOnThePictureAsItWasDrawn()
    {
        Camera camera = new() { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 4f), View = CameraView.Flat };
        ScreenSize screen = new(800, 600);

        Sprite standing = Sprite.CreateStanding(sheet, new Vector3(1f, 0f, 2f), height: 1.5f, camera, screen);

        float stretched = 1.5f * camera.GetUprightStretch(new Vector3(1f, 0f, 2f), screen);
        Assert.Equal(new Vector2(3f, stretched), standing.Size);
        Assert.Equal(new Vector3(1f, stretched / 2f, 2f), standing.Position);
        Assert.Equal(SpriteFacing.Upright, standing.Facing);
        Assert.True(standing.IsLit);
    }

    [Fact]
    public void AGivenSizeWins()
    {
        Assert.Equal(new Vector2(-3f, 7f), SpriteInstance.Create(new Sprite(sheet) { Size = new Vector2(-3f, 7f) }).Size);
    }

    [Fact]
    public void TheRegionBecomesPartsOfTheTexture()
    {
        SpriteInstance instance = SpriteInstance.Create(new Sprite(sheet) { Region = new PixelRegion(50, 25, 100, 50) });

        Assert.Equal(new Vector4(0.25f, 0.25f, 0.75f, 0.75f), instance.TextureArea);
        Assert.Equal(new Vector4(0f, 0f, 1f, 1f), SpriteInstance.Create(new Sprite(sheet)).TextureArea);
    }

    [Fact]
    public void ANewSpriteIsWhiteAndInTheMiddleOfTheWorld()
    {
        SpriteInstance instance = SpriteInstance.Create(new Sprite(sheet));

        Assert.Equal(new PackedColor(255, 255, 255, 255), instance.Tint);
        Assert.Equal(Vector3.Zero, instance.Center);
        Assert.Equal(0f, instance.Rotation);
    }

    [Theory]
    [InlineData(-1, 0, 10, 10)]
    [InlineData(0, -1, 10, 10)]
    [InlineData(0, 0, 0, 10)]
    [InlineData(0, 0, 10, 0)]
    [InlineData(191, 0, 10, 10)]
    [InlineData(0, 91, 10, 10)]
    [InlineData(int.MaxValue, 0, int.MaxValue, 1)]
    public void ARegionThatIsNotOnTheSheetIsRejected(int x, int y, int width, int height)
    {
        ArgumentException error = Assert.Throws<ArgumentException>(
            () => SpriteInstance.Create(new Sprite(sheet) { Region = new PixelRegion(x, y, width, height) }));

        Assert.Contains("200 by 100", error.Message);
    }

    [Fact]
    public void ARegionMayTouchTheEdges()
    {
        SpriteInstance instance = SpriteInstance.Create(new Sprite(sheet) { Region = new PixelRegion(190, 90, 10, 10) });

        Assert.Equal(new Vector4(0.95f, 0.9f, 1f, 1f), instance.TextureArea);
    }

    [Fact]
    public void ImpossibleNumbersAreRejected()
    {
        Assert.Throws<ArgumentException>(
            () => SpriteInstance.Create(new Sprite(sheet) { Position = new Vector3(0f, 0f, float.NaN) }));
        Assert.Throws<ArgumentException>(
            () => SpriteInstance.Create(new Sprite(sheet) { Size = new Vector2(float.PositiveInfinity, 1f) }));
        Assert.Throws<ArgumentException>(() => SpriteInstance.Create(new Sprite(sheet) { Rotation = float.NaN }));
    }

    [Fact]
    public void ASpriteWithoutASheetIsRejected()
    {
        Assert.Throws<ArgumentException>(() => SpriteInstance.Create(default));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void ASheetNeedsAScaleAboveZero(float pixelsPerUnit)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpriteSheet(FakeGraphics.CreateTexture(), pixelsPerUnit));
    }

    [Fact]
    public void AWholeThingHasOnlyZerosForItsFigure()
    {
        PartOfFigure part = SpriteInstance.Create(new Sprite(FakeGraphics.CreateSheet())).Part;

        Assert.Equal(default, part);
        Assert.False(part.IsPart);
        Assert.Equal(1f, part.Stretch);
    }

    [Fact]
    public void APartKnowsWhereItsFigureStands()
    {
        Sprite arm = new(FakeGraphics.CreateSheet())
        {
            Position = new Vector3(3f, 2f, 5f),
            PartOf = new SpriteFigure(new Vector3(2.5f, 0f, 5.25f), Width: 3f) { Stretch = 1.5f },
        };

        PartOfFigure part = SpriteInstance.Create(arm).Part;

        Assert.True(part.IsPart);
        Assert.Equal((-0.5f, 0.25f, 1.5f, 1.5f), ((float)part.ToFigureX, (float)part.ToFigureZ, (float)part.HalfWidth, part.Stretch));
    }

    [Theory]
    [InlineData(float.NaN, 1f, 1f)]
    [InlineData(0f, 0f, 1f)]
    [InlineData(0f, 1f, 0f)]
    [InlineData(0f, 1f, float.PositiveInfinity)]
    public void AFigureNeedsPossibleNumbers(float x, float width, float stretch)
    {
        Sprite arm = new(FakeGraphics.CreateSheet()) { PartOf = new SpriteFigure(new Vector3(x, 0f, 0f), width) { Stretch = stretch } };

        Assert.ThrowsAny<ArgumentException>(() => SpriteInstance.Create(arm));
    }

    [Fact]
    public void ASpriteOnTheScreenCannotBeAPartOfAFigure()
    {
        Sprite arm = new(FakeGraphics.CreateSheet()) { PartOf = new SpriteFigure(Vector3.Zero, Width: 1f) };
        Frame frame = FakeGraphics.CreateFrame();

        Assert.Contains("PartOf", Assert.Throws<ArgumentException>(() => frame.DrawOnScreen(arm)).Message);
        Assert.Contains("PartOf", Assert.Throws<ArgumentException>(() => frame.DrawOnScreen(arm, new ScreenArea(0f, 0f, 9f, 9f))).Message);
    }

    [Fact]
    public void TheStructuresForTheShadersHaveNoGaps()
    {
        Assert.Equal(56, Unsafe.SizeOf<SpriteInstance>());
        Assert.Equal(36, Unsafe.SizeOf<GpuMeshVertex>());
        Assert.Equal(160, Unsafe.SizeOf<MeshUniforms>());
        Assert.Equal(176, Unsafe.SizeOf<SceneUniforms>());
        Assert.Equal(160, Unsafe.SizeOf<SilhouetteUniforms>());
        Assert.Equal(112, Unsafe.SizeOf<LightUniforms>());
        Assert.Equal(80, Unsafe.SizeOf<EffectsUniforms>());
        Assert.Equal(96, Unsafe.SizeOf<BrightSkyUniforms>());
        Assert.Equal(16, Unsafe.SizeOf<BlurredBackgroundUniforms>());
        Assert.Equal(16, Unsafe.SizeOf<DistanceUniforms>());
        Assert.Equal(32, Unsafe.SizeOf<EyeUniforms>());
        Assert.Equal(32, Unsafe.SizeOf<BendPlacement>());
        Assert.Equal(64, Unsafe.SizeOf<BendUniforms>());
        Assert.Equal(4, Unsafe.SizeOf<PackedColor>());
    }
}
