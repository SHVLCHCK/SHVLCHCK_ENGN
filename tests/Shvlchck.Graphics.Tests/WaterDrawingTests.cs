// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws water with the real graphics card. The camera looks at 0,0,0 from the side of +Z, and the water is at the height 0.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class WaterDrawingTests : DrawingTest
{
    private static readonly Color Green = new(0f, 1f, 0f);

    /// <summary>Straight down, so that a pixel's way through the water is its depth.</summary>
    private const float Down = -MathF.PI / 2f;

    private readonly Mesh surface;

    public WaterDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        surface = Device.CreateMesh(CreateLevel(halfSize: 200f));
        StartWaterFrame(pitch: -0.3f);
    }

    public override void Dispose()
    {
        surface.Dispose();
        base.Dispose();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void AThingAboveTheWaterIsInItsMirror(bool hasBrightLight, bool hasSmoothEdges)
    {
        StartWaterFrame(pitch: -0.3f, hasBrightLight);
        DrawBox(Red, new Vector3(8f, 10f, -6f));
        Frame.Draw(new Water(surface, CreateMirror()));

        Image picture = Draw(hasSmoothEdges);

        // The box is right of the middle, and so is its picture in the mirror.
        (Vector2 box, Vector2 mirrored) = (FindOnPicture(new Vector3(8f, 10f, 0f)), FindOnPicture(new Vector3(8f, -10f, 0f)));
        Assert.True(picture.GetPixel((int)box.X, (int)box.Y).Red > 0.9f);
        Color inMirror = picture.GetPixel((int)mirrored.X, (int)mirrored.Y);
        Color onOtherSide = picture.GetPixel(Size - 1 - (int)mirrored.X, (int)mirrored.Y);
        Assert.True(inMirror.Red > onOtherSide.Red + 0.1f, $"The mirror shows {inMirror}, and {onOtherSide} on the other side.");
    }

    /// <summary>The less the look goes down, the more the water mirrors.</summary>
    [Fact]
    public void AFlatLookMirrorsMoreThanASteepOne()
    {
        float Measure(float pitch)
        {
            StartWaterFrame(pitch);
            Frame.UseSky(new Sky { TopColor = Color.White, HorizonColor = Color.White });
            Frame.Draw(new Water(surface, CreateMirror()));
            return Draw().GetPixel(Middle, Middle).Red;
        }

        float steep = Measure(Down);
        float middle = Measure(-0.35f);
        float flat = Measure(-0.12f);

        // Straight down it is 2 of 100, which is 0.15 on the scale of the screen.
        Assert.Equal(FromLinear(0.02f), steep, 0.02f);
        Assert.True(middle > steep + 0.05f && flat > middle + 0.2f, $"{steep}, {middle}, {flat}");
    }

    /// <summary>The deep water is dark and lets nothing through, so everything on the picture comes from the mirror.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NothingBelowTheWaterIsInItsMirror(bool hasSmoothEdges)
    {
        Water water = new(surface, CreateMirror());
        Frame.Draw(water);
        byte[] without = Draw(hasSmoothEdges).Pixels.ToArray();

        StartWaterFrame(pitch: -0.3f);
        DrawBox(Red, new Vector3(0f, -9f, 0f));
        DrawBox(Red, new Vector3(-10f, -6.05f, 14f));
        Frame.Draw(water);

        Assert.Equal(without, Draw(hasSmoothEdges).Pixels.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheColorOfTheGroundGoesAwayWithTheDepth(bool hasBrightLight)
    {
        WaterLook look = CreateClear();
        look.ClearDistance = 10f;
        look.DeepColor = new Color(0f, 0.2f, 0.4f);
        Vector3 halvings = new WaterLookPose(look).Halvings;

        foreach (float depth in new[] { 2f, 5f, 20f })
        {
            StartWaterFrame(Down, hasBrightLight);
            DrawBox(Color.White, new Vector3(0f, -depth - 6f, 0f));
            Frame.Draw(new Water(surface, look));

            Color actual = Draw().GetPixel(Middle, Middle);

            Color deep = look.DeepColor;
            Assert.Equal(MixWithDepth(deep.Red, halvings.X * depth), actual.Red, 0.02f);
            Assert.Equal(MixWithDepth(deep.Green, halvings.Y * depth), actual.Green, 0.02f);
            Assert.Equal(MixWithDepth(deep.Blue, halvings.Z * depth), actual.Blue, 0.02f);
        }

        Assert.True(halvings.X > halvings.Y && halvings.Y > halvings.Z);
    }

    /// <summary>Half of the light is gone at the distance that the game says, on average of the three colors.</summary>
    [Fact]
    public void TheClearDistanceSaysWhereHalfOfTheLightIsGone()
    {
        Vector3 halvings = new WaterLookPose(new WaterLook { ClearDistance = 4f }).Halvings;

        Assert.Equal(1f, (halvings.X + halvings.Y + halvings.Z) / 3f * 4f, 0.0001f);
    }

    /// <summary>The post begins at the surface, and strong waves bend everything below it.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NothingInFrontOfTheWaterGetsIntoWhatIsBehindIt(bool hasSmoothEdges)
    {
        WaterLook look = CreateClear();
        look.RippleStrength = 1f;
        look.RippleSize = 12f;
        look.ClearDistance = 1000f;
        look.DeepColor = Color.Black;
        StartWaterFrame(pitch: -0.5f);
        DrawGround(depth: 12f);
        DrawPost();
        Image withoutWater = Draw(hasSmoothEdges);
        Frame.Draw(new Water(surface, look));

        Image picture = Draw(hasSmoothEdges);

        int moved = 0;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Color before = withoutWater.GetPixel(x, y);
                Color after = picture.GetPixel(x, y);
                moved += MathF.Abs(before.Green - after.Green) > 0.05f ? 1 : 0;

                // The ground is green and the post red. Only the pixels of the post had red before.
                bool isPost = IsRedNear(withoutWater, x, y);
                Assert.True(isPost || after.Red < 0.02f, $"The pixel at ({x}, {y}) has {after.Red} of the post.");
            }
        }

        Assert.True(moved > 100, $"Only {moved} pixels moved.");
    }

    /// <summary>One sees through the water at the lower thing, but the upper one covers the water.</summary>
    [Fact]
    public void SeeThroughThingsAreInFrontOfOrBehindTheSurface()
    {
        WaterLook look = CreateClear();
        look.ClearDistance = 0.01f;
        look.DeepColor = new Color(0f, 0f, 1f);
        StartWaterFrame(Down);
        Frame.Draw(new Water(surface, look));
        DrawLying(Red with { Alpha = 0.99f }, new Vector3(-10f, -2f, 0f));
        DrawLying(Red with { Alpha = 0.99f }, new Vector3(10f, 2f, 0f));

        Image picture = Draw();

        Assert.True(picture.GetPixel(Middle - 10, Middle).Red < 0.02f);
        Assert.True(picture.GetPixel(Middle + 10, Middle).Red > 0.9f);
    }

    [Fact]
    public void TheShoreHasNoLine()
    {
        WaterLook look = CreateClear();
        look.ClearDistance = 0.01f;
        look.ShoreDepth = 4f;
        float last = 1f;

        foreach (float depth in new[] { 0.05f, 1f, 2f, 3f, 4f })
        {
            StartWaterFrame(Down);
            DrawBox(Color.White, new Vector3(0f, -depth - 6f, 0f));
            Frame.Draw(new Water(surface, look));

            float now = Draw().GetPixel(Middle, Middle).Red;

            Assert.InRange(now, last - 0.5f, last + 0.001f);
            last = now;
        }

        Assert.True(last < 0.05f, $"{last}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARingChangesThePictureWhereItIs(bool hasBrightLight)
    {
        WaterRings rings = new(new Vector2(-50f), new Vector2(100f), cellSize: 0.5f, _ => true);
        Water water = new(surface, CreateClear()) { Rings = rings };
        StartWaterFrame(Down, hasBrightLight);
        DrawGround(depth: 8f);
        Frame.Draw(water);
        Image calm = Draw();
        rings.Touch(new Vector2(12f, 0f), radius: 6f, depth: 4f);
        StartWaterFrame(Down, hasBrightLight);
        DrawGround(depth: 8f);
        Frame.Draw(water);

        Image moved = Draw();

        Assert.True(CountChanges(calm, moved, fromColumn: Middle, toColumn: Size) > 30);
        Assert.Equal(0, CountChanges(calm, moved, fromColumn: 0, toColumn: Middle));
    }

    [Fact]
    public void EachNumberOfTheLookChangesThePicture()
    {
        foreach (Action<WaterLook> change in new Action<WaterLook>[]
        {
            look => look.DeepColor = Red,
            look => look.ClearDistance = 1f,
            look => look.Mirror = 0f,
            look => look.MirrorSize = 0.1f,
            look => look.RippleStrength = 0.9f,
            look => look.RippleSize = 3f,
            look => look.RippleSpeed = 3f,
            look => look.Gusts = 0f,
            look => look.GustSize = 200f,
            look => look.Bending = 0f,
            look => look.Glitter = 0f,
            look => look.ShoreDepth = 20f,
        })
        {
            WaterLook look = new() { RippleSize = 20f, GustSize = 40f, ClearDistance = 20f };
            byte[] before = DrawLake(look);
            change(look);
            Assert.NotEqual(before, DrawLake(look));
        }
    }

    /// <summary>The first number says how much time went by, so the same time gives the same picture.</summary>
    [Fact]
    public void ThePictureIsTheSameInEachRun()
    {
        WaterLook look = new() { RippleSize = 20f };

        Assert.Equal(DrawLake(look, seconds: 2f), DrawLake(look, seconds: 2f));
        Assert.NotEqual(DrawLake(look, seconds: 2f), DrawLake(look, seconds: 2.5f));
    }

    /// <summary>A second water at another height mirrors the sky, and one at the same height shares the mirror.</summary>
    [Theory]
    [InlineData(0f, true)]
    [InlineData(-1f, false)]
    public void WatersAtTheSameHeightShareTheMirror(float height, bool mirrorsTheBox)
    {
        using Mesh small = Device.CreateMesh(CreateLevel(halfSize: 30f));
        StartWaterFrame(pitch: -0.3f);
        DrawBox(Red, new Vector3(8f, 10f, -6f));
        Frame.Draw(new Water(small, CreateMirror()) { Position = new Vector3(-300f, 0f, -300f) });
        Frame.Draw(new Water(small, CreateMirror()) { Position = new Vector3(0f, height, 0f) });

        // The first one is not on the picture, so it does not take the mirror.
        Frame.Draw(new Water(small, CreateMirror()) { Position = new Vector3(-31f, 0f, 0f) });
        int? found = WaterFinder.FindMirror(Frame.DrawList.Waters, Frame.CameraPose, aspectRatio: 1f);
        Assert.Equal(1, found);
        Assert.Equal(mirrorsTheBox, Frame.DrawList.Waters[2].IsAtHeight(Frame.DrawList.Waters[1].Area.Height));
        Draw();
    }

    [Fact]
    public void ItWorksFromBelow()
    {
        StartWaterFrame(pitch: 1.2f);
        Frame.UseSky(new Sky { TopColor = Green, HorizonColor = Green });
        Frame.Draw(new Water(surface, CreateMirror()));

        Color above = Draw().GetPixel(Middle, Middle);

        Assert.True(above.Green > 0.9f, $"{above}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePictureCanChangeItsSize(bool hasSmoothEdges)
    {
        WaterLook look = new() { RippleSize = 20f };
        AssertThePictureCanChangeItsSize(hasSmoothEdges, () =>
        {
            UseWaterCamera(pitch: -0.4f);
            DrawWorld(look, seconds: 1f);
        });
    }

    [Fact]
    public void ItMakesNoGarbage()
    {
        WaterRings rings = new(new Vector2(-50f), new Vector2(100f), cellSize: 0.5f, _ => true);
        rings.Touch(Vector2.Zero, radius: 5f, depth: 1f);
        Frame.Draw(new Water(surface, new WaterLook()) { Rings = rings });

        Assert.Equal(MeasureGarbageOfThePictureAlone(), MeasureGarbage());
    }

    [Fact]
    public void AFlatCameraIsRefused()
    {
        StartFrame();
        Frame.Draw(new Water(surface, new WaterLook()));

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(Frame.ThrowIfWrong);

        Assert.Contains("Water needs CameraView.Perspective", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WaterAboveTheEffectsIsRefused()
    {
        Frame.UseEffects(new WorldEffects { LastLayer = 1 });
        Frame.Draw(new Water(surface, new WaterLook()) { Layer = 2 });

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(Frame.ThrowIfWrong);

        Assert.Contains("water on layer 2", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMeshThatIsNotLevelIsRefused()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => Frame.Draw(new Water(Box, new WaterLook())));

        Assert.Contains("not flat and level", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WaterWithoutAMeshOrLookIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Frame.Draw(default(Water)));
        Assert.Throws<ArgumentException>(() => Frame.Draw(new Water(surface, null!)));
        Assert.Throws<ArgumentException>(() => Frame.Draw(new Water(surface, new WaterLook()) { Seconds = float.NaN }));
    }

    [Fact]
    public void AFreedMeshIsRefused()
    {
        Mesh freed = Device.CreateMesh(CreateLevel(halfSize: 1f));
        Frame.Draw(new Water(freed, new WaterLook()));
        freed.Dispose();

        Assert.Throws<ObjectDisposedException>(Frame.ThrowIfWrong);
    }

    private static MeshData CreateLevel(float halfSize)
    {
        MeshVertex Corner(float x, float z)
        {
            return new MeshVertex(new Vector3(x * halfSize, 0f, z * halfSize), Vector2.Zero, Color.White);
        }

        return new MeshData([Corner(-1f, -1f), Corner(-1f, 1f), Corner(1f, 1f), Corner(1f, -1f)], [0, 1, 2, 0, 2, 3]);
    }

    /// <summary>Dark, calm water that lets nothing through.</summary>
    private static WaterLook CreateMirror()
    {
        return new WaterLook { DeepColor = Color.Black, ClearDistance = 0.001f, RippleStrength = 0f, Glitter = 0f, ShoreDepth = 0f, MirrorSize = 1f };
    }

    /// <summary>Calm water that mirrors nothing.</summary>
    private static WaterLook CreateClear()
    {
        return new WaterLook { Mirror = 0f, RippleStrength = 0f, Glitter = 0f, ShoreDepth = 0f };
    }

    private static float MixWithDepth(float deep, float halvings)
    {
        float share = MathF.Pow(2f, -halvings);
        return FromLinear(share + (ToLinear(deep) * (1f - share)));
    }

    private static bool IsRedNear(Image picture, int x, int y)
    {
        for (int row = Math.Max(y - 1, 0); row <= Math.Min(y + 1, Size - 1); row++)
        {
            for (int column = Math.Max(x - 1, 0); column <= Math.Min(x + 1, Size - 1); column++)
            {
                if (picture.GetPixel(column, row).Red > 0.02f)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int CountChanges(Image first, Image second, int fromColumn, int toColumn)
    {
        int count = 0;

        for (int y = 0; y < Size; y++)
        {
            for (int x = fromColumn; x < toColumn; x++)
            {
                count += first.GetPixel(x, y) == second.GetPixel(x, y) ? 0 : 1;
            }
        }

        return count;
    }

    private void StartWaterFrame(float pitch, bool hasBrightLight = false)
    {
        Frame.Begin(blend: 1f, new ScreenSize(Size, Size));
        UseWaterCamera(pitch);

        if (hasBrightLight)
        {
            Frame.UseBrightLight(new BrightLight { WhiteFrom = 1f, GlareStrength = 0f });
        }
    }

    private void UseWaterCamera(float pitch)
    {
        Frame.UseCamera(new Camera
        {
            ViewHeight = Size,
            View = CameraView.Perspective,
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, pitch),
        });
    }

    private void DrawBox(Color color, Vector3 position)
    {
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = position, Tint = color });
    }

    /// <summary>Stripes on the ground show how far the water bends it.</summary>
    private void DrawGround(float depth)
    {
        for (int stripe = -12; stripe <= 12; stripe++)
        {
            Frame.Draw(new MeshInstance(Box, White.Texture)
            {
                Position = new Vector3(stripe * 6f, -depth - 6f, 0f),
                Scale = new Vector3(0.5f, 1f, 40f),
                Tint = Green with { Green = stripe % 2 == 0 ? 0.3f : 0.9f },
            });
        }
    }

    private void DrawPost()
    {
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 24f, 0f), Scale = new Vector3(0.6f, 4f, 0.6f), Tint = Red });
    }

    private void DrawLying(Color color, Vector3 position)
    {
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = position, Scale = new Vector3(0.7f, 0.01f, 0.7f), Tint = color });
    }

    private void DrawWorld(WaterLook look, float seconds)
    {
        Frame.UseSky(new Sky());
        Frame.UseHaze(new Haze { StartDistance = 50f, HalfDistance = 200f });
        Frame.UseLight(new Light { Direction = new Vector3(0f, -1f, 1.5f), ShadowDistance = 200f });
        DrawBox(Red, new Vector3(8f, 10f, -6f));
        DrawBox(Orange, new Vector3(-8f, -7f, 6f));
        DrawGround(depth: 12f);
        Frame.Draw(new Water(surface, look) { Seconds = seconds });
    }

    private byte[] DrawLake(WaterLook look, float seconds = 1f)
    {
        StartWaterFrame(pitch: -0.5f);
        DrawWorld(look, seconds);
        return Draw().Pixels.ToArray();
    }

    /// <summary>The picture that tests get back is an array, which is garbage too.</summary>
    private long MeasureGarbageOfThePictureAlone()
    {
        using ImageRenderer renderer = new(Device, new ScreenSize(Size, Size));
        Frame empty = new(Device);
        empty.Begin(blend: 1f, new ScreenSize(Size, Size));

        for (int count = 0; count < 5; count++)
        {
            renderer.Draw(empty);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        renderer.Draw(empty);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private Vector2 FindOnPicture(Vector3 place)
    {
        Vector4 onPicture = Vector4.Transform(new Vector4(place, 1f), Frame.CameraPose.GetWorldToClip(aspectRatio: 1f));
        return new Vector2((onPicture.X / onPicture.W) + 1f, 1f - (onPicture.Y / onPicture.W)) * Middle;
    }
}
