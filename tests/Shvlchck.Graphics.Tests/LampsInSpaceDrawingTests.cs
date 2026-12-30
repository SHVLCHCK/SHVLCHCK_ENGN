// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws lamps in a world with depth with the real graphics card, and compares single pixels with numbers worked out by hand.</summary>
/// <remarks>The camera looks at a wall, whose surface is at Z 0. There, one unit of the world is one pixel.</remarks>
[Collection(GraphicsCard.CollectionName)]
public sealed class LampsInSpaceDrawingTests : DrawingTest
{
    private const float OneStep = 1f / 255f;

    private readonly Mesh wall;
    private readonly Light darkness = new() { Strength = 0f, AmbientStrength = 0f, HasShadows = false };

    public LampsInSpaceDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        wall = Device.CreateMesh(MeshData.CreateBox(new Vector3(400f, 400f, 2f)));
        StartNight();
    }

    public override void Dispose()
    {
        wall.Dispose();
        base.Dispose();
    }

    [Theory]
    [InlineData(0f, 10f)]
    [InlineData(12f, 10f)]
    [InlineData(-25f, 30f)]
    public void ASurfaceGetsAsMuchLightAsTheDistanceAndTheAngleSay(float aside, float height)
    {
        DrawWall();
        Frame.Draw(new Lamp(50f) { Position = new Vector3(0f, 0f, height), Strength = 0.9f });

        float expected = FindLight(new Vector2(aside + 0.5f, 0.5f), height, reach: 50f, strength: 0.9f);

        AssertColor(CreateGray(FromLinear(expected)), Draw(), Middle + (int)aside, Middle - 1);
    }

    [Fact]
    public void TwoLampsAddUp()
    {
        Lamp left = new(60f) { Position = new Vector3(-15f, 0f, 12f), Strength = 1.5f, Color = Orange };
        Lamp right = new(40f) { Position = new Vector3(10f, 5f, 8f), Strength = 0.7f };

        Image first = DrawWallWith(left);
        Image second = DrawWallWith(right);
        Image both = DrawWallWith(left, right);

        foreach (int x in new[] { 5, 20, Middle, 45, 60 })
        {
            Color a = first.GetPixel(x, Middle);
            Color b = second.GetPixel(x, Middle);
            Color expected = new(AddUp(a.Red, b.Red), AddUp(a.Green, b.Green), AddUp(a.Blue, b.Blue));
            AssertColor(expected, both, x, Middle);
        }
    }

    [Fact]
    public void ALampAddsToTheSunAndToTheLightFromEverywhere()
    {
        darkness.Direction = -Vector3.UnitZ;
        darkness.Strength = 0.3f;
        darkness.AmbientStrength = 0.1f;
        StartNight();
        DrawWall();
        Frame.Draw(new Lamp(50f) { Position = new Vector3(0.5f, 0.5f, 10f), Strength = 0.5f });

        float expected = 0.4f + FindLight(Vector2.Zero, 10f, reach: 50f, strength: 0.5f);

        AssertColor(CreateGray(FromLinear(expected)), Draw(), Middle, Middle - 1);
    }

    [Fact]
    public void TheLightEndsAtItsReachWithoutAnEdge()
    {
        const float Reach = 25f;
        darkness.AmbientStrength = 0.02f;
        StartNight();
        DrawWall();
        Frame.Draw(new Lamp(Reach) { Position = new Vector3(0f, 0f, 3f), Strength = 1f });
        Image picture = Draw();
        Color night = picture.GetPixel(0, 0);

        // The lamp is 3 units above the wall, so its light ends a little before 25 units on the wall.
        Assert.Equal(night, picture.GetPixel(Middle + 25, Middle));
        Assert.True(picture.GetPixel(Middle + 18, Middle).Red > night.Red);

        for (int x = Middle + 15; x < Size - 1; x++)
        {
            float change = picture.GetPixel(x, Middle).Red - picture.GetPixel(x + 1, Middle).Red;
            Assert.InRange(change, 0f, 7.5f * OneStep);
        }

        // The last visible steps are the smallest.
        Assert.InRange(picture.GetPixel(Middle + 22, Middle).Red - night.Red, 0f, 2.5f * OneStep);
    }

    [Fact]
    public void AConeShinesOnlyInItsDirectionAndEndsSoftly()
    {
        Lamp cone = new(200f) { Position = new Vector3(0.5f, 0.5f, 20f), Direction = -Vector3.UnitZ, ConeDegrees = 90f, Strength = 1f };
        Image picture = DrawWallWith(cone);
        Image allAround = DrawWallWith(cone with { Direction = Vector3.Zero });

        // The middle has the full light. The cone ends at 45 degrees, which is 20 units to the side.
        Assert.Equal(allAround.GetPixel(Middle, Middle - 1), picture.GetPixel(Middle, Middle - 1));
        Assert.Equal(allAround.GetPixel(Middle + 6, Middle - 1), picture.GetPixel(Middle + 6, Middle - 1));
        Assert.Equal(Color.Black, picture.GetPixel(Middle + 21, Middle - 1));

        for (int x = Middle; x < Size - 1; x++)
        {
            float change = picture.GetPixel(x, Middle - 1).Red - picture.GetPixel(x + 1, Middle - 1).Red;
            Assert.InRange(change, 0f, 0.13f);
        }
    }

    [Fact]
    public void AConeThatShinesAwayLightsNothing()
    {
        Image picture = DrawWallWith(new Lamp(100f) { Position = new Vector3(0f, 0f, 10f), Direction = Vector3.UnitZ, Strength = 9f });

        AssertPlain(Color.Black, picture);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALampNeverMakesAnythingDarker(bool hasHaze)
    {
        Random random = new(7);

        for (int round = 0; round < 12; round++)
        {
            Image before = DrawMixedWorld(hasHaze, lamps: []);
            Lamp[] lamps = [.. Enumerable.Range(0, 1 + (round * 3)).Select(_ => CreateAnyLamp(random))];
            Image after = DrawMixedWorld(hasHaze, lamps);

            for (int index = 0; index < before.Pixels.Length; index++)
            {
                Assert.True(after.Pixels[index] >= before.Pixels[index], $"Round {round}, number {index} of the pixels got darker.");
            }
        }
    }

    [Fact]
    public void ASideThatFacesAwayStaysDark()
    {
        AssertPlain(Color.Black, DrawWallWith(new Lamp(100f) { Position = new Vector3(0f, 0f, -20f), Strength = 10f }));
    }

    [Fact]
    public void ALampLightsSpritesThatAskForIt()
    {
        Lamp lamp = new(100f) { Position = new Vector3(0f, 0f, 20f), Strength = 1f };
        darkness.AmbientStrength = 0.05f;

        StartNight();
        DrawTwoSprites();
        Image dark = Draw();
        StartNight();
        DrawTwoSprites();
        Frame.Draw(lamp);
        Image lit = Draw();

        // The left one takes the light, and the right one always has its own color.
        AssertColor(CreateGray(FromLinear(0.05f)), dark, Middle - 10, Middle);
        AssertColor(Color.White, dark, Middle + 10, Middle);
        AssertColor(Color.White, lit, Middle + 10, Middle);
        float light = FindLight(new Vector2(-9.5f, 0f), 20f, reach: 100f, strength: 1f, softness: 0.6f);
        AssertColor(CreateGray(FromLinear(0.05f + light)), lit, Middle - 10, Middle);
    }

    [Fact]
    public void LightFromBehindReachesASpriteALittle()
    {
        Frame.Draw(CreateLitSprite());
        Frame.Draw(new Lamp(1000f) { Position = new Vector3(0f, 0f, -20f), Strength = 1f });

        AssertColor(CreateGray(FromLinear(0.2f)), Draw(), Middle, Middle);
    }

    [Fact]
    public void ASpriteThatShinesKeepsItsColorInTheDark()
    {
        Frame.Draw(CreateLitSprite() with { Glow = new Glow(1f), Tint = Orange });

        AssertColor(Orange, Draw(), Middle, Middle);
    }

    [Theory]
    [InlineData(-0.5f)]
    [InlineData(-3f)]
    public void AStandingSpriteIsNotInItsOwnShadow(float steepness)
    {
        Light sun = new() { Direction = new Vector3(1f, steepness, -0.3f), Strength = 1f, AmbientStrength = 0f, ShadowDistance = 60f };
        Frame.UseLight(sun);
        Frame.Draw(CreateLitSprite() with { Facing = SpriteFacing.Upright });
        Image withShadows = Draw();

        StartNight();
        sun.HasShadows = false;
        Frame.UseLight(sun);
        Frame.Draw(CreateLitSprite() with { Facing = SpriteFacing.Upright });

        Assert.Equal(Draw().Pixels, withShadows.Pixels);
    }

    [Fact]
    public void AStandingSpriteIsDarkInTheShadowOfSomethingElse()
    {
        Frame.UseLight(new Light { Direction = -Vector3.UnitZ, Strength = 1f, AmbientStrength = 0.1f, ShadowDistance = 80f });
        Frame.Draw(CreateLitSprite());

        // The box is beside the way from the camera to the sprite's right half, but between that and the sun.
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(14f, 0f, 25f) });
        Image picture = Draw();

        AssertColor(CreateGray(FromLinear(0.1f)), picture, Middle + 9, Middle);
        AssertColor(Color.White, picture, Middle - 9, Middle);
    }

    [Fact]
    public void HazeLiesInFrontOfWhatALampLights()
    {
        Haze haze = new() { Color = Red, HalfDistance = 1000f };
        Lamp lamp = new(80f) { Position = new Vector3(0f, 0f, 10f), Strength = 1f };
        Color clear = DrawWallWith(lamp).GetPixel(Middle, Middle);

        StartNight();
        Frame.UseHaze(haze);
        DrawWall();
        Frame.Draw(lamp);
        Color hazy = Draw().GetPixel(Middle, Middle);

        float share = 1f - (hazy.Green / clear.Green);
        Assert.InRange(share, 0.01f, 0.5f);
        Assert.Equal(clear.Red + ((1f - clear.Red) * share), hazy.Red, tolerance: 0.02f);
    }

    [Fact]
    public void InBrightLightALampCanMakeAWallWhiterThanWhite()
    {
        float once = DrawBright(strength: 4f, new BrightLight { GlareStrength = 0f, Brightness = 0.1f });
        float twice = DrawBright(strength: 8f, new BrightLight { GlareStrength = 0f, Brightness = 0.1f });

        Assert.True(once > 0.2f);
        Assert.Equal(2f, ToLinear(twice) / ToLinear(once), tolerance: 0.06f);
    }

    [Fact]
    public void PlainAndBrightLightShowTheSameLamps()
    {
        Lamp lamp = new(60f) { Position = new Vector3(5f, 0f, 15f), Strength = 0.3f, Direction = new Vector3(-0.2f, 0f, -1f) };
        Image plain = DrawSolidWorld(hasBrightLight: false, lamp);
        Image bright = DrawSolidWorld(hasBrightLight: true, lamp);

        for (int y = 0; y < Size; y += 4)
        {
            for (int x = 0; x < Size; x += 4)
            {
                AssertColor(plain.GetPixel(x, y), bright, x, y);
            }
        }
    }

    [Fact]
    public void LampsShineWithSmoothEdgesAndOnTheLayersAboveTheEffects()
    {
        Lamp lamp = new(60f) { Position = new Vector3(0f, 0f, 15f), Strength = 1f };
        Color expected = DrawWallWith(lamp).GetPixel(Middle, Middle);
        AssertColor(expected, DrawWallAboveEffects(lamp, hasSmoothEdges: false), Middle, Middle);
        AssertColor(expected, DrawWallAboveEffects(lamp, hasSmoothEdges: true), Middle, Middle);
    }

    [Fact]
    public void AFrameWithoutLampsLooksTheSameAfterOneWithLamps()
    {
        Image before = DrawMixedWorld(hasHaze: false);
        DrawMixedWorld(hasHaze: false, new Lamp(50f) { Position = new Vector3(0f, 0f, 9f) });

        Assert.Equal(before.Pixels, DrawMixedWorld(hasHaze: false).Pixels);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(60, false)]
    [InlineData(60, true)]
    public void LampsMakeNoGarbage(int count, bool hasBrightLight)
    {
        if (hasBrightLight)
        {
            Frame.UseBrightLight(new BrightLight());
        }

        DrawWall();
        DrawTwoSprites();

        for (int index = 0; index < count; index++)
        {
            Frame.Draw(new Lamp(20f + index) { Position = new Vector3(index - 30f, 0f, 10f) });
        }

        long image = Size * Size * 4;
        Assert.InRange(MeasureGarbage(), 0, image + 1000);
    }

    /// <summary>Gives the light that arrives on the wall by the rule in WorldLighting.hlsli.</summary>
    /// <param name="aside">How far a place of the wall is from the one below the lamp.</param>
    /// <param name="height">How far the lamp is from the wall.</param>
    /// <param name="reach">How far the light reaches.</param>
    /// <param name="strength">How strong it is.</param>
    /// <param name="softness">How much light reaches a surface that faces away.</param>
    private static float FindLight(Vector2 aside, float height, float reach, float strength, float softness = 0f)
    {
        float distance = new Vector3(aside, height).Length();
        float share = distance / reach;
        float rest = 1f - (share * share);
        float facing = float.Lerp(height / distance, 1f, softness);
        return strength * facing * rest * rest / (1f + (8f * share * share));
    }

    private static float AddUp(float first, float second)
    {
        return FromLinear(ToLinear(first) + ToLinear(second));
    }

    private static Lamp CreateAnyLamp(Random random)
    {
        return new Lamp(5f + (random.NextSingle() * 60f))
        {
            Position = new Vector3(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle()) * 60f,
            Strength = random.NextSingle() * 3f,
            Color = new Color(random.NextSingle(), random.NextSingle(), random.NextSingle()),
            Direction = random.Next(2) == 0 ? Vector3.Zero : new Vector3(random.NextSingle() - 0.5f, 0.3f, -1f),
            ConeSoftness = random.NextSingle(),
        };
    }

    private Sprite CreateLitSprite()
    {
        return new Sprite(White) { Size = new Vector2(24f), IsLit = true };
    }

    private void DrawTwoSprites()
    {
        Frame.Draw(new Sprite(White) { Position = new Vector3(-10f, 0f, 0f), Size = new Vector2(12f), IsLit = true });
        Frame.Draw(new Sprite(White) { Position = new Vector3(10f, 0f, 0f), Size = new Vector2(12f) });
    }

    private void StartNight()
    {
        StartFrame(CameraView.Perspective);
        Frame.UseLight(darkness);
    }

    private void DrawWall(int layer = 0)
    {
        Frame.Draw(new MeshInstance(wall, White.Texture) { Position = new Vector3(0f, 0f, -1f), Layer = layer });
    }

    private Image DrawWallWith(params Lamp[] lamps)
    {
        StartNight();
        DrawWall();
        DrawLamps(lamps);
        return Draw();
    }

    private Image DrawWallAboveEffects(in Lamp lamp, bool hasSmoothEdges)
    {
        StartNight();
        Frame.UseEffects(new WorldEffects { LastLayer = 0, LightColor = Color.Black });
        DrawWall(layer: 1);
        Frame.Draw(lamp);
        return Draw(hasSmoothEdges);
    }

    private float DrawBright(float strength, BrightLight brightLight)
    {
        StartNight();
        Frame.UseBrightLight(brightLight);
        DrawWall();
        Frame.Draw(new Lamp(100f) { Position = new Vector3(0f, 0f, 10f), Strength = strength });
        return Draw().GetPixel(Middle, Middle).Red;
    }

    private void DrawLamps(ReadOnlySpan<Lamp> lamps)
    {
        foreach (ref readonly Lamp lamp in lamps)
        {
            Frame.Draw(lamp);
        }
    }

    /// <summary>Draws a world without see-through things, which bright light mixes in another way than plain light.</summary>
    private Image DrawSolidWorld(bool hasBrightLight, in Lamp lamp)
    {
        StartNight();

        if (hasBrightLight)
        {
            Frame.UseBrightLight(new BrightLight { GlareStrength = 0f });
        }

        DrawWall();
        Frame.Draw(CreateLitSprite());
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(-18f, 18f, 5f), Tint = Orange });
        Frame.Draw(lamp);
        return Draw();
    }

    /// <summary>Draws a wall, a box, sprites of every kind and something see-through.</summary>
    private Image DrawMixedWorld(bool hasHaze, params Lamp[] lamps)
    {
        StartNight();
        Frame.UseLight(new Light { Strength = 0.1f, AmbientStrength = 0.05f, ShadowDistance = 80f });

        if (hasHaze)
        {
            Frame.UseHaze(new Haze { Color = Gray, HalfDistance = 300f });
        }

        DrawWall();
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(-18f, 10f, 5f), Tint = Orange });
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(18f, 12f, 8f), Tint = Orange with { Alpha = 0.5f } });

        for (int index = 0; index < 6; index++)
        {
            Frame.Draw(new Sprite(White)
            {
                Position = new Vector3((index * 9f) - 22f, -15f, index),
                Size = new Vector2(8f),
                Facing = (SpriteFacing)(index % 3),
                Tint = index % 2 == 0 ? Red : Gray with { Alpha = 0.6f },
                Glow = new Glow(index == 4 ? 0.5f : 0f),
                IsLit = index != 3,
            });
        }

        DrawLamps(lamps);
        return Draw();
    }
}
