// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws things with a material with the real graphics card, and compares them with numbers that are known.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class MaterialDrawingTests : DrawingTest
{
    /// <summary>How far the camera is from 0,0,0. It looks along -Z.</summary>
    private const float EyeDistance = 30f;

    private static readonly Color Blue = new(0f, 0f, 1f);

    private readonly Mesh ball;

    public MaterialDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        ball = Device.CreateMesh(MeshData.CreateBall(10f, 64));
        StartSpace();
    }

    public override void Dispose()
    {
        ball.Dispose();
        base.Dispose();
    }

    /// <summary>
    /// Everything around the ball is equally gray, and so is the light from everywhere. Whatever it is made of, a white ball then cannot be told
    /// from what is behind it. If it were brighter, it would give back more light than it gets.
    /// </summary>
    [Theory]
    [InlineData(1f, 0f, 0f)]
    [InlineData(0.6f, 0f, 0f)]
    [InlineData(0.1f, 0f, 0f)]
    [InlineData(1f, 1f, 0f)]
    [InlineData(0.5f, 1f, 0f)]
    [InlineData(0f, 1f, 0f)]
    [InlineData(0.7f, 0f, 1f)]
    public void AWhiteBallGivesBackTheLightThatItGets(float roughness, float metalness, float coat)
    {
        UseEvenLight();
        Frame.Draw(new MeshInstance(ball, new Material { Roughness = roughness, Metalness = metalness, Coat = coat }));

        Image picture = Draw();

        float given = ToLinear(Gray.Red);

        foreach (int x in new[] { Middle, Middle + 6, Middle + 11 })
        {
            float back = ToLinear(picture.GetPixel(x, Middle).Red);
            Assert.InRange(back, given * 0.9f, given * 1.02f);
        }
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(0.7f)]
    public void AWhiteRoughBallGivesBackNoMoreOfTheSunThanItGets(float roughness)
    {
        const float Strength = 0.6f;
        UseBlackSky();
        Frame.UseLight(new Light { Direction = -Vector3.UnitZ, Strength = Strength, AmbientStrength = 0f, HasShadows = false });
        Frame.Draw(new MeshInstance(ball, new Material { Roughness = roughness }));

        float back = ToLinear(Draw().GetPixel(Middle, Middle).Red);

        Assert.InRange(back, Strength * 0.85f, Strength * 1.03f);
    }

    /// <summary>
    /// One red box is far away in a direction, and nothing else is there. A mirror that is turned to it shows it, and the same mirror does not
    /// when the box is on the other side.
    /// </summary>
    [Theory]
    [InlineData(1f, 0.3f, 0.4f)]
    [InlineData(-1f, 0.4f, 0.1f)]
    [InlineData(0.3f, 1f, 0.4f)]
    [InlineData(-0.4f, -1f, 0.3f)]
    [InlineData(0.4f, 0.3f, 1f)]
    [InlineData(-0.3f, -0.5f, 1f)]
    [InlineData(1f, 0.2f, -0.5f)]
    public void AMirrorShowsWhatIsThere(float x, float y, float z)
    {
        Vector3 toBox = Vector3.Normalize(new Vector3(x, y, z));

        Color found = DrawMirror(toBox, toBox);
        Assert.True(found.Red > 0.95f && found.Green < 0.05f, $"The mirror shows {found}.");

        foreach (Vector3 other in new[] { new Vector3(-x, y, z), new Vector3(x, -y, z), new Vector3(x, y, -z) })
        {
            Assert.True(DrawMirror(toBox, Vector3.Normalize(other)).Red < 0.05f, $"The mirror to {toBox} shows a box at {other}.");
        }
    }

    [Fact]
    public void WithoutSurroundingsAMirrorShowsTheSky()
    {
        Frame.UseSky(new Sky { TopColor = Red, HorizonColor = Red, GroundColor = Blue, HorizonDegrees = 1f });
        DrawTowards(Vector3.Normalize(new Vector3(0.2f, 1f, 0.2f)), CreateMirror());
        AssertColor(Red, Draw(), Middle, Middle);
    }

    [Theory]
    [InlineData(0.3f, 1f)]
    [InlineData(0.8f, 0f)]
    public void TwoLampsAddUp(float roughness, float metalness)
    {
        Lamp left = new(60f) { Position = new Vector3(-12f, 6f, 18f), Strength = 0.3f };
        Lamp right = new(60f) { Position = new Vector3(9f, -4f, 20f), Strength = 0.2f, Color = Orange };

        Vector3 Measure(params Lamp[] lamps)
        {
            StartSpace();
            UseBlackSky();
            Frame.UseLight(new Light { Strength = 0f, AmbientStrength = 0f });

            foreach (Lamp lamp in lamps)
            {
                Frame.Draw(lamp);
            }

            Frame.Draw(new MeshInstance(ball, new Material { Roughness = roughness, Metalness = metalness }));
            Color color = Draw().GetPixel(Middle - 2, Middle - 1);
            return new Vector3(ToLinear(color.Red), ToLinear(color.Green), ToLinear(color.Blue));
        }

        Vector3 sum = Measure(left) + Measure(right);
        Vector3 both = Measure(left, right);

        Assert.True(sum.X > 0.01f);
        Assert.True((sum - both).Length() < 0.008f, $"{sum} is not {both}.");
    }

    /// <summary>The same pattern is drawn once so large that every part of it is seen, and once so small that a pixel covers many of them.</summary>
    [Theory]
    [InlineData(MaterialPattern.Wood)]
    [InlineData(MaterialPattern.Scratches)]
    [InlineData(MaterialPattern.Brushed)]
    [InlineData(MaterialPattern.Stone)]
    [InlineData(MaterialPattern.Cracks)]
    [InlineData(MaterialPattern.Gravel)]
    [InlineData(MaterialPattern.Grass)]
    [InlineData(MaterialPattern.Paving)]
    [InlineData(MaterialPattern.Soil)]
    [InlineData(MaterialPattern.Lava)]
    public void APatternHasTheSameColorFromNearAndFar(MaterialPattern pattern)
    {
        ScreenSize size = new(384, 384);
        using ImageRenderer renderer = CreateRenderer(size, hasSmoothEdges: false);

        Vector3 Measure(float patternSize)
        {
            const int Pictures = 6;
            Vector3 sum = Vector3.Zero;

            for (int index = 0; index < Pictures; index++)
            {
                Frame.Begin(blend: 1f, size);
                Frame.UseCamera(new Camera { ViewHeight = size.Height });
                Material material = new()
                {
                    Color = new Color(0.9f, 0.6f, 0.3f),
                    PatternColor = new Color(0.2f, 0.3f, 0.6f),
                    Pattern = pattern,
                    PatternSize = patternSize,
                    PatternOffset = new Vector3(index * 71.3f, index * 33.7f, index * 17.1f) * patternSize,
                    GlowStrength = 0.4f,
                    GlowColor = Color.White,
                };
                UseBlackSky();
                Frame.UseLight(new Light { Strength = 0f, AmbientStrength = 0.6f });
                Frame.Draw(new MeshInstance(Box, material) { Scale = new Vector3(100f, 100f, 1f) });
                sum += FindAverage(renderer.Draw(Frame)) / Pictures;
            }

            return sum;
        }

        Vector3 near = Measure(patternSize: 12f);
        Vector3 far = Measure(patternSize: 0.3f);

        Assert.True((near - far).Length() < 0.1f * near.Length(), $"From near it is {near}, and from far {far}.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AThingWithoutAMaterialStaysAsItWas(bool hasBrightLight)
    {
        void DrawWorld()
        {
            StartSpace();
            Frame.UseSky(new Sky());
            Frame.UseHaze(new Haze { StartDistance = 10f, HalfDistance = 90f });
            Frame.UseLight(new Light { Direction = new Vector3(0.3f, -0.6f, -0.7f) });
            Frame.Draw(new Lamp(40f) { Position = new Vector3(5f, 9f, 12f) });

            if (hasBrightLight)
            {
                Frame.UseBrightLight(new BrightLight());
            }

            Frame.Draw(new MeshInstance(Box, White.Texture) { Tint = Orange, Rotation = Quaternion.CreateFromYawPitchRoll(0.5f, 0.4f, 0f) });
        }

        DrawWorld();
        byte[] without = Draw(hasSmoothEdges: true).Pixels.ToArray();

        DrawWorld();
        Frame.UseSurroundings(new Surroundings { Size = 32 });
        Frame.Draw(new MeshInstance(Box, new Material { Pattern = MaterialPattern.Stone }) { Position = new Vector3(0f, 0f, 500f) });

        Assert.Equal(without, Draw(hasSmoothEdges: true).Pixels.ToArray());
    }

    [Fact]
    public void WetStoneIsDarkerAndMirrorsMore()
    {
        (float Color, float Highest) Measure(float wetness)
        {
            StartSpace();
            UseBlackSky();
            Frame.UseLight(new Light { Direction = new Vector3(-0.3f, -0.3f, -1f), Strength = 0.7f, AmbientStrength = 0.2f, HasShadows = false });
            Frame.Draw(new MeshInstance(ball, new Material { Color = Gray, Roughness = 0.9f, Wetness = wetness }));
            Image picture = Draw();
            float highest = 0f;

            for (int index = 0; index < Size * Size; index++)
            {
                highest = MathF.Max(highest, picture.GetPixel(index % Size, index / Size).Red);
            }

            return (picture.GetPixel(Middle - 9, Middle + 9).Red, highest);
        }

        (float dry, float dryShine) = Measure(0f);
        (float damp, _) = Measure(0.5f);
        (float wet, float wetShine) = Measure(1f);

        Assert.True(dry > damp + 0.03f && damp > wet + 0.03f, $"{dry}, {damp}, {wet}");
        Assert.True(wetShine > dryShine + 0.1f, $"{dryShine}, {wetShine}");
    }

    [Fact]
    public void OnlyLavaMoves()
    {
        byte[] DrawAt(MaterialPattern pattern, float seconds)
        {
            StartSpace();
            Frame.Draw(new MeshInstance(ball, new Material { Pattern = pattern, PatternSize = 6f, GlowStrength = 1f, Seconds = seconds }));
            return Draw().Pixels.ToArray();
        }

        Assert.NotEqual(DrawAt(MaterialPattern.Lava, 0f), DrawAt(MaterialPattern.Lava, 3f));
        Assert.Equal(DrawAt(MaterialPattern.Cracks, 0f), DrawAt(MaterialPattern.Cracks, 3f));
    }

    /// <summary>A pattern in the world goes on over the edge between two things, and the other one belongs to the thing.</summary>
    [Fact]
    public void APatternStaysInTheWorldOrMovesWithTheThing()
    {
        byte[] DrawAt(float x, bool isInWorld)
        {
            Frame.Begin(blend: 1f, new ScreenSize(Size, Size));
            Frame.UseCamera(new Camera { ViewHeight = Size });
            Material material = new() { Pattern = MaterialPattern.Gravel, PatternSize = 9f, IsPatternInWorld = isInWorld };
            Frame.Draw(new MeshInstance(Box, material) { Scale = new Vector3(20f, 20f, 1f), Position = new Vector3(x, 0f, 0f) });
            return Draw().Pixels.ToArray();
        }

        Assert.Equal(DrawAt(0f, isInWorld: true), DrawAt(20f, isInWorld: true));
        Assert.NotEqual(DrawAt(0f, isInWorld: false), DrawAt(20f, isInWorld: false));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GlassGivesItsColorToWhatIsBehindIt(bool hasBrightLight)
    {
        if (hasBrightLight)
        {
            Frame.UseBrightLight(new BrightLight());
        }

        UseBlackSky();
        DrawBack(Gray, Gray);
        Frame.Draw(new MeshInstance(Box, CreateGlass(new Color(1f, 0.5f, 0f), thickness: 12f)));

        Color through = Draw().GetPixel(Middle, Middle);

        // About 8 of 100 are mirrored by the two sides of the glass.
        float gray = ToLinear(Gray.Red) * 0.92f;
        Assert.Equal(FromLinear(gray), through.Red, 0.02f);
        Assert.Equal(FromLinear(gray * ToLinear(0.5f)), through.Green, 0.02f);
        Assert.Equal(0f, through.Blue, 0.02f);
    }

    [Fact]
    public void ABallOfGlassTurnsThePictureUpsideDown()
    {
        UseBlackSky();
        DrawBack(top: Red, bottom: Blue);
        Frame.Draw(new MeshInstance(ball, CreateGlass(Color.White, thickness: 20f)));

        Image picture = Draw();

        // The ball is about 22 pixels in radius.
        Color high = picture.GetPixel(Middle, Middle - 7);
        Color low = picture.GetPixel(Middle, Middle + 7);
        Assert.True(high.Blue > 0.8f && high.Red < 0.2f, $"High up, it shows {high}.");
        Assert.True(low.Red > 0.8f && low.Blue < 0.2f, $"Low down, it shows {low}.");
        Assert.True(picture.GetPixel(Middle, 4).Red > 0.9f);
    }

    /// <summary>With smooth edges, a pass that reads the picture behind it must not write the next one at the same place.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EachPaneOfGlassShowsTheOnesBehindIt(bool hasSmoothEdges)
    {
        // What was on the frame before must not shine through.
        DrawTwoPanes(Blue, hasSmoothEdges);
        StartSpace();
        Color through = DrawTwoPanes(Color.White, hasSmoothEdges);

        float each = ToLinear(0.8f) * 0.92f;
        Assert.Equal(FromLinear(each * each), through.Red, 0.02f);
        Assert.Equal(through.Blue, through.Red, 0.02f);
    }

    private Color DrawTwoPanes(Color back, bool hasSmoothEdges)
    {
        UseBlackSky();
        DrawBack(back, back);
        MeshInstance pane = new(Box, CreateGlass(new Color(0.8f, 0.8f, 0.8f), thickness: 1f)) { Scale = new Vector3(1f, 1f, 1f / 12f) };

        // The nearer one is drawn first by the game, but it has to come last.
        Frame.Draw(pane with { Position = new Vector3(0f, 0f, 10f) });
        Frame.Draw(pane with { Position = new Vector3(0f, 0f, 0f) });
        return Draw(hasSmoothEdges).GetPixel(Middle, Middle);
    }

    [Fact]
    public void GlassNeverShowsWhatIsInFrontOfIt()
    {
        UseBlackSky();
        DrawBack(Blue, Blue);
        Frame.Draw(new MeshInstance(ball, CreateGlass(Color.White, thickness: 20f)));
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(4f, 0f, 14f), Scale = new Vector3(0.2f, 0.2f, 0.1f), Tint = Red });

        Image picture = Draw();

        for (int x = Middle - 18; x < Middle + 3; x++)
        {
            Assert.True(picture.GetPixel(x, Middle).Red < 0.35f, $"At {x}, the glass shows {picture.GetPixel(x, Middle)}.");
        }
    }

    [Fact]
    public void AThingCanShineInTheDark()
    {
        UseBlackSky();
        Frame.UseLight(new Light { Strength = 0f, AmbientStrength = 0f });
        Frame.Draw(new MeshInstance(ball, new Material { GlowColor = Orange, GlowStrength = 1f }));

        AssertColor(Orange, Draw(), Middle, Middle);
    }

    [Fact]
    public void AStrongGlowDazzlesInBrightLight()
    {
        float MeasureBeside(float strength)
        {
            StartSpace();
            UseBlackSky();
            Frame.UseBrightLight(new BrightLight());
            Frame.UseLight(new Light { Strength = 0f, AmbientStrength = 0f });
            Frame.Draw(new MeshInstance(ball, new Material { Color = Color.Black, GlowColor = Color.White, GlowStrength = strength }));
            return Draw().GetPixel(Middle, 3).Red;
        }

        Assert.True(MeasureBeside(60f) > MeasureBeside(0f) + 0.05f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HazeHidesAThingFarAway(bool hasBrightLight)
    {
        Image DrawInHaze(MeshInstance thing)
        {
            StartSpace();

            if (hasBrightLight)
            {
                Frame.UseBrightLight(new BrightLight());
            }

            Frame.UseHaze(new Haze { Color = Orange, StartDistance = 1f, HalfDistance = 1f });
            Frame.Draw(thing);
            return Draw();
        }

        Color plain = DrawInHaze(new MeshInstance(ball, White.Texture)).GetPixel(Middle, Middle);
        Assert.True(plain.Red < 0.95f && plain.Blue < 0.3f);
        AssertColor(plain, DrawInHaze(new MeshInstance(ball, new Material { GlowStrength = 1f })), Middle, Middle);
    }

    [Fact]
    public void ThePictureOfTheSurroundingsIsTakenOnlyWhenTheGameAsks()
    {
        Surroundings surroundings = new() { Size = 32 };
        Vector3 direction = Vector3.Normalize(new Vector3(1f, 0.2f, 0.3f));

        Assert.True(DrawMirror(direction, direction, surroundings).Red > 0.9f);
        Assert.True(DrawMirror(direction, -direction, surroundings).Red > 0.9f);

        surroundings.TakeAgain();
        Assert.True(DrawMirror(direction, -direction, surroundings).Red < 0.1f);
    }

    [Fact]
    public void ASpreadPictureOfTheSurroundingsIsReadyAfterSevenPictures()
    {
        Surroundings surroundings = new() { Size = 32, IsSpread = true };
        Vector3 direction = Vector3.Normalize(new Vector3(1f, 0.2f, 0.3f));

        for (int count = 1; count < 7; count++)
        {
            Assert.True(DrawMirror(direction, direction, surroundings).Red < 0.1f, $"It was ready after {count} pictures.");
        }

        Assert.True(DrawMirror(direction, direction, surroundings).Red > 0.9f);
    }

    /// <summary>In a room, a mirror that is not where the picture was taken still shows the wall in the right place.</summary>
    [Fact]
    public void ARoomPutsTheWallsInTheRightPlace()
    {
        Color Measure(bool hasRoom)
        {
            Surroundings surroundings = new() { Size = 256, Place = new Vector3(0f, 60f, 0f) };

            if (hasRoom)
            {
                surroundings.SetRoom(new Vector3(-100f), new Vector3(100f));
            }

            StartSpace();
            UseBlackSky();
            Frame.UseSurroundings(surroundings);

            // The mark is on the wall, right beside the mirror and far below the place of the picture.
            Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(101f, 0f, 0f), Scale = new Vector3(0.1f, 3f, 3f), Tint = Red });
            DrawTowards(Vector3.UnitX, CreateMirror());
            return Draw().GetPixel(Middle, Middle);
        }

        Assert.True(Measure(hasRoom: true).Red > 0.9f);
        Assert.True(Measure(hasRoom: false).Red < 0.1f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePictureCanChangeItsSize(bool hasSmoothEdges)
    {
        AssertThePictureCanChangeItsSize(
            hasSmoothEdges,
            () =>
            {
                Frame.UseCamera(CreateCamera());
                Frame.UseSky(new Sky());
                Frame.UseLight(new Light());
                Frame.UseBrightLight(new BrightLight());
                DrawBack(Red, Blue);
                Frame.Draw(new MeshInstance(ball, CreateGlass(Color.White, thickness: 20f)) { Position = new Vector3(6f, 0f, 0f) });
                Frame.Draw(new MeshInstance(ball, new Material { Pattern = MaterialPattern.Wood, Coat = 1f }) { Position = new Vector3(-9f, 0f, 0f) });
            });
    }

    [Fact]
    public void DrawingMakesNoGarbage()
    {
        long pictureAlone = MeasureGarbage();
        StartSpace();
        Frame.UseSky(new Sky());
        Frame.UseLight(new Light());
        Frame.UseSurroundings(new Surroundings { Size = 32 });
        DrawBack(Red, Blue);
        Frame.Draw(new MeshInstance(ball, CreateGlass(Color.White, thickness: 20f)));
        Frame.Draw(new MeshInstance(Box, new Material { Pattern = MaterialPattern.Lava, GlowStrength = 3f }));

        Assert.Equal(pictureAlone, MeasureGarbage());
    }

    private static Material CreateMirror()
    {
        return new Material { Metalness = 1f, Roughness = 0f };
    }

    private static Material CreateGlass(Color color, float thickness)
    {
        return new Material { Color = color, Clearness = 1f, Roughness = 0f, Thickness = thickness };
    }

    private static Camera CreateCamera()
    {
        Camera camera = new() { View = CameraView.Perspective };
        camera.LookFrom(new Vector3(0f, 0f, EyeDistance), Vector3.Zero);
        return camera;
    }

    private static Vector3 FindAverage(Image picture)
    {
        Vector3 sum = Vector3.Zero;

        for (int index = 0; index < picture.Width * picture.Height; index++)
        {
            Color color = picture.GetPixel(index % picture.Width, index / picture.Width);
            sum += new Vector3(ToLinear(color.Red), ToLinear(color.Green), ToLinear(color.Blue));
        }

        return sum / (picture.Width * picture.Height);
    }

    private void StartSpace()
    {
        Frame.Begin(blend: 1f, new ScreenSize(Size, Size));
        Frame.UseCamera(CreateCamera());
    }

    private void UseBlackSky()
    {
        Frame.UseSky(new Sky { TopColor = Color.Black, HorizonColor = Color.Black, GroundColor = Color.Black });
    }

    private void UseEvenLight()
    {
        Frame.UseSky(new Sky { TopColor = Gray, HorizonColor = Gray, GroundColor = Gray });
        Frame.UseLight(new Light { Strength = 0f, AmbientColor = Gray, AmbientStrength = 1f });
    }

    /// <summary>Fills the picture behind everything with two colors.</summary>
    private void DrawBack(Color top, Color bottom)
    {
        MeshInstance half = new(Box, White.Texture) { Scale = new Vector3(100f, 100f, 0.1f) };
        Frame.Draw(half with { Position = new Vector3(0f, 600f, -40f), Tint = top });
        Frame.Draw(half with { Position = new Vector3(0f, -600f, -40f), Tint = bottom });
    }

    /// <summary>Draws a flat side that mirrors a direction to the viewer.</summary>
    private void DrawTowards(Vector3 direction, Material material)
    {
        Vector3 facing = Vector3.Normalize(direction + Vector3.UnitZ);
        Vector3 axis = Vector3.Cross(Vector3.UnitZ, facing);
        Quaternion turn = axis.Length() < 0.0001f
            ? Quaternion.Identity
            : Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), MathF.Acos(facing.Z));

        // The middle of its front is at 0,0,0.
        Frame.Draw(new MeshInstance(Box, material) { Rotation = turn, Position = -facing * 6f });
    }

    private Color DrawMirror(Vector3 mirrored, Vector3 toBox, Surroundings? surroundings = null)
    {
        StartSpace();
        UseBlackSky();
        Frame.UseSurroundings(surroundings ?? new Surroundings { Size = 64 });
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = toBox * 200f, Scale = new Vector3(5f), Tint = Red });
        DrawTowards(mirrored, CreateMirror());
        return Draw().GetPixel(Middle, Middle);
    }
}
