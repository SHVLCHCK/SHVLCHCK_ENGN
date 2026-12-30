// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws copies of meshes, grass, flags and wind with the real graphics card, and compares them with what the code works out.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class FoliageDrawingTests : DrawingTest
{
    private static readonly ScreenSize Large = new(200, 200);

    private readonly ImageRenderer large;

    public FoliageDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        large = CreateRenderer(Large, hasSmoothEdges: true);
    }

    public override void Dispose()
    {
        large.Dispose();
        base.Dispose();
    }

    /// <summary>Copies are only a faster way to draw, so they look as if each was drawn by itself: also in light, shadow, haze, mirrors and glow.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void CopiesLookLikeSingleMeshes(bool hasBrightLight, bool hasSmoothEdges)
    {
        MeshCopy[] places = CreatePlaces();
        using MeshCopies copies = Device.CreateMeshCopies(places);
        using Mesh water = Device.CreateMesh(CreateLevel(halfSize: 300f, height: 0f));

        StartWorld();
        Frame.Draw(new CopiedMesh(Box, White.Texture, copies));
        Image together = Draw(hasSmoothEdges);
        StartWorld();

        foreach (MeshCopy place in places)
        {
            Frame.Draw(new MeshInstance(Box, White.Texture) { Position = place.Position, Rotation = place.Rotation, Scale = place.Scale, Tint = place.Tint });
        }

        PictureAssert.AssertAlike(Draw(hasSmoothEdges), together, mostDifference: 3);

        void StartWorld()
        {
            Frame.Begin(blend: 1f, new ScreenSize(Size, Size));
            Camera camera = new() { View = CameraView.Perspective };
            camera.LookFrom(new Vector3(0f, 60f, 150f), Vector3.Zero);
            Frame.UseCamera(camera);

            if (hasBrightLight)
            {
                Frame.UseBrightLight(new BrightLight());
            }

            Frame.UseLight(new Light { Direction = new Vector3(0.4f, -1f, -0.5f), ShadowDistance = 400f });
            Frame.UseHaze(new Haze { HalfDistance = 300f });
            Frame.UseBackgroundBlur(new BackgroundBlur { SharpUntil = 150f });
            Frame.Draw(new Lamp(90f) { Position = new Vector3(20f, 40f, 30f), Color = Orange });
            Frame.Draw(new Water(water, new WaterLook { Glitter = 0f }));
            DrawSprite(Red, new Vector3(0f, 10f, -415f), 200f, new Glow(2f));
        }
    }

    /// <summary>
    /// A small box on a long invisible stick shows how far a copy bends, and the code can work that out from the wind that it finds at the same
    /// place. So this compares the wind of the graphics card with the one of the code, at places with and without gusts.
    /// </summary>
    [Fact]
    public void TheWindOfTheGraphicsCardIsTheOneOfTheCode()
    {
        const float Height = 60f;
        const float Bend = 70f;
        Wind wind = new() { Speed = 9f, Degrees = 35f, Gusts = 1f, GustSize = 11f };
        wind.Step(123.4f);
        using Mesh onStick = Device.CreateMesh(Move(MeshData.CreateBox(new Vector3(5f)), Vector3.UnitY * Height));
        float slowest = float.MaxValue;
        float fastest = 0f;

        for (int index = 0; index < 24; index++)
        {
            Vector3 root = new((index * 7.3f) - 90f, 0f, (index * index * 1.9f) - 400f);
            using MeshCopies copies = Device.CreateMeshCopies([new MeshCopy(root)]);
            Frame.Begin(blend: 1f, Large);
            Camera camera = new();
            camera.LookFrom(root + (Vector3.UnitY * 90f), root + (Vector3.UnitZ * -0.01f));
            camera.ViewHeight = Large.Height;
            Frame.UseCamera(camera);
            Frame.Clear(Color.Black);
            Frame.Draw(new CopiedMesh(onStick, White.Texture, copies) { Wind = wind, Sway = new Sway(Height, Bend) });

            float speed = wind.FindSpeed(root);
            slowest = MathF.Min(slowest, speed);
            fastest = MathF.Max(fastest, speed);
            float flutter = wind.GetPose(1f).Uniforms.Flutter;
            float phase = (root.X * 0.37f) + (root.Z * 0.53f);
            float swinging = 0.75f + (0.25f * MathF.Sin(flutter + phase)) + (0.1f * MathF.Sin((3f * flutter) + (phase * 2.3f)));
            float turn = float.DegreesToRadians(Bend) * (1f - MathF.Exp(-speed / 9f)) * swinging;
            Vector3 way = Vector3.Normalize(wind.AverageVelocity) * (Height * (1f - MathF.Cos(turn)) / turn);

            Vector2 found = FindMiddle(large.Draw(Frame)) - new Vector2(Large.Width / 2f);
            Assert.Equal(way.X, found.X, 0.7f);
            Assert.Equal(way.Z, found.Y, 0.7f);
        }

        Assert.True(fastest > slowest * 3f, "The places should be in gusts and between them.");
    }

    /// <summary>
    /// A rod that bends evenly has its tip on a curve that only its length decides: when the tip is seen at an angle a from upright, the whole rod
    /// turns by 2a, and it is as long as the straight way times a/sin(a).
    /// </summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(4f)]
    [InlineData(10f)]
    [InlineData(40f)]
    public void ABladeKeepsItsLength(float speed)
    {
        const float Length = 70f;
        Wind wind = new() { Speed = speed, Gusts = 0f };
        using GrassField field = Device.CreateGrassField(CreateLevel(halfSize: 0.5f, height: 0f), new GrassPlan { BladesPerUnit = 1f });
        Assert.Equal(1, field.BladeCount);
        GrassLook look = new() { Height = Length, HeightDifference = 0f, Width = 12f, Softness = 0.9f, Lean = 0f, Shine = 0f, RootColor = Color.White, TipColor = Color.White };
        Frame.Begin(blend: 1f, Large);
        Frame.UseCamera(new Camera { ViewHeight = Large.Height });
        Frame.Clear(Color.Black);
        Frame.Draw(new Grass(field, look) { Wind = wind });

        Image picture = large.Draw(Frame);
        Vector2 tip = FindFarthest(picture, new Vector2(Large.Width / 2f));
        Vector2 way = tip - new Vector2(Large.Width / 2f);
        float angle = MathF.Atan2(way.X, -way.Y);
        float length = MathF.Abs(angle) < 0.01f ? way.Length() : way.Length() * angle / MathF.Sin(angle);

        Assert.InRange(length, Length - 5f, Length + 2f);
        Assert.True(speed == 0f || angle > 0.15f, "The wind should bend the blade to the right.");
    }

    /// <summary>
    /// Blades that go in the distance must not vanish at once. Between two pictures, no more may change than the camera itself changes, so no step
    /// stands out from the others.
    /// </summary>
    [Fact]
    public void NoGrassPopsWhenTheCameraMoves()
    {
        using GrassField field = Device.CreateGrassField(CreateLevel(halfSize: 40f, height: 0f), new GrassPlan { BladesPerUnit = 30f });
        GrassLook look = new() { FullDistance = 4f, Reach = 30f, Height = 0.6f, Width = 0.05f, RootColor = Color.White, TipColor = Color.White };
        List<double> changes = [];
        byte[]? before = null;

        for (int index = 0; index < 60; index++)
        {
            Frame.Begin(blend: 1f, Large);
            Camera camera = new() { View = CameraView.Perspective };
            Vector3 eye = new(0f, 1.7f, 8f - (index * 0.02f));
            camera.LookFrom(eye, eye - (Vector3.UnitZ * 10f));
            Frame.UseCamera(camera);
            Frame.Clear(Color.Black);
            Frame.Draw(new Grass(field, look));
            byte[] now = large.Draw(Frame).Pixels.ToArray();

            if (before is not null)
            {
                changes.Add(now.Zip(before, (one, other) => Math.Abs(one - other)).Average());
            }

            before = now;
        }

        changes.Sort();
        Assert.True(changes[0] > 0.0, "The camera should move.");
        Assert.True(changes[^1] < changes[changes.Count / 2] * 1.5, $"A picture changed by {changes[^1]}, and usually by {changes[changes.Count / 2]}.");
    }

    [Fact]
    public void GrassBendsAwayFromWhatGoesThroughIt()
    {
        using GrassField field = Device.CreateGrassField(CreateLevel(halfSize: 0.5f, height: 0f), new GrassPlan { BladesPerUnit = 1f });
        GrassLook look = new() { Height = 40f, HeightDifference = 0f, Width = 6f, Lean = 0f, RootColor = Color.White, TipColor = Color.White };

        Assert.True(FindTip([new GrassPush(new Vector3(-10f, 5f, 0f), 15f)]).X > 15f);
        Assert.True(FindTip([new GrassPush(new Vector3(10f, 5f, 0f), 15f)]).X < -15f);
        Assert.InRange(FindTip([new GrassPush(new Vector3(-10f, 90f, 0f), 15f)]).X, -4f, 4f);
        Assert.InRange(FindTip([new GrassPush(new Vector3(-90f, 5f, 0f), 15f)]).X, -4f, 4f);
        Assert.InRange(FindTip([]).X, -4f, 4f);

        Vector2 FindTip(ReadOnlySpan<GrassPush> pushes)
        {
            Frame.Begin(blend: 1f, Large);
            Frame.UseCamera(new Camera { ViewHeight = Large.Height });
            Frame.Clear(Color.Black);
            Frame.Draw(new Grass(field, look), pushes);
            return FindFarthest(large.Draw(Frame), new Vector2(Large.Width / 2f)) - new Vector2(Large.Width / 2f);
        }
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(6f)]
    [InlineData(20f)]
    public void ADrawnFlagHasTheShapeThatTheCodeSays(float speed)
    {
        Wind wind = new() { Speed = speed, Gusts = 0f };
        wind.Step(2.3f);
        Flag flag = new(White.Texture, new Vector3(-60f, 60f, 0f), new Vector2(100f, 60f)) { Wind = wind, Tint = Red };
        Frame.Begin(blend: 1f, Large);
        Frame.UseCamera(new Camera { ViewHeight = Large.Height });
        Frame.Clear(Color.Black);
        Frame.Draw(flag);
        Image picture = large.Draw(Frame);
        FlagUniforms shape = FlagUniforms.From(flag, wind.GetPose(1f));
        float right = float.MinValue;
        float low = float.MaxValue;

        for (int column = 0; column <= FlagUniforms.Columns; column++)
        {
            for (int row = 0; row <= FlagUniforms.Rows; row++)
            {
                Vector3 place = shape.FindPlace(column, (float)row / FlagUniforms.Rows);
                right = MathF.Max(right, place.X);
                low = MathF.Min(low, place.Y);
            }
        }

        (Vector2 first, Vector2 last) = FindEdges(picture);
        Assert.Equal(-60f + 100f, first.X, 2f);
        Assert.Equal(100f + right, last.X, 2f);
        Assert.Equal(100f - low, last.Y, 2f);
    }

    /// <summary>A wind of 4 units each second carries clouds exactly as fast as they go by themselves.</summary>
    [Fact]
    public void CloudsGoWithTheWind()
    {
        Wind wind = new() { Speed = 4f, Degrees = 70f };
        wind.Step(10f);

        Image alone = DrawClouds(new SkyClouds { WindDegrees = 70f }, seconds: 10f);

        PictureAssert.AssertAlike(alone, DrawClouds(new SkyClouds { Wind = wind }, seconds: 0f), mostDifference: 1);
        Assert.NotEqual(alone.Pixels.ToArray(), DrawClouds(new SkyClouds { WindDegrees = 70f }, seconds: 0f).Pixels.ToArray());

        Image DrawClouds(SkyClouds clouds, float seconds)
        {
            StartFrame(CameraView.Perspective);
            Frame.UseSky(new Sky { Clouds = clouds, Seconds = seconds });
            return Draw();
        }
    }

    [Fact]
    public void WaterIsFlatWithoutWind()
    {
        using Mesh water = Device.CreateMesh(CreateLevel(halfSize: 300f, height: 0f));
        Image flat = DrawWater(new WaterLook { RippleStrength = 0f, Gusts = 0f }, wind: null);
        WaterLook look = new() { RippleStrength = 0.8f, RippleSize = 20f };

        PictureAssert.AssertAlike(flat, DrawWater(look, new Wind { Speed = 0f }), mostDifference: 1);
        Assert.NotEqual(flat.Pixels.ToArray(), DrawWater(look, new Wind { Speed = 8f }).Pixels.ToArray());

        Image DrawWater(WaterLook waterLook, Wind? wind)
        {
            Frame.Begin(blend: 1f, new ScreenSize(Size, Size));
            Camera camera = new() { View = CameraView.Perspective };
            camera.LookFrom(new Vector3(0f, 30f, 100f), Vector3.Zero);
            Frame.UseCamera(camera);
            Frame.UseSky(new Sky());
            Frame.UseLight(new Light());
            Frame.Draw(new Water(water, waterLook) { Wind = wind, Seconds = 2f });
            return Draw();
        }
    }

    [Fact]
    public void NothingMakesGarbage()
    {
        Wind wind = new();
        using GrassField field = Device.CreateGrassField(CreateLevel(halfSize: 20f, height: 0f), new GrassPlan { BladesPerUnit = 10f });
        using MeshCopies copies = Device.CreateMeshCopies(CreatePlaces());
        GrassLook look = new();
        StartFrame(CameraView.Perspective);
        Frame.UseLight(new Light());
        Frame.Draw(new MeshInstance(Box, White.Texture));
        long without = MeasureGarbage();
        Frame.Draw(new Grass(field, look) { Wind = wind, ThrowsShadow = true }, [new GrassPush(Vector3.Zero, 1f)]);
        Frame.Draw(new CopiedMesh(Box, White.Texture, copies) { Wind = wind, Sway = new Sway(12f, 10f) });
        Frame.Draw(new Flag(White.Texture, Vector3.Zero, Vector2.One) { Wind = wind });

        Assert.Equal(without, MeasureGarbage());
    }

    [Fact]
    public void CopiesCanGetNewPlaces()
    {
        using MeshCopies copies = Device.CreateMeshCopies([new MeshCopy(new Vector3(-20f, 0f, 0f))]);
        Assert.Equal((Color.White, Color.Black), DrawCopies());
        copies.Replace([new MeshCopy(new Vector3(20f, 0f, 0f))]);
        Assert.Equal((Color.Black, Color.White), DrawCopies());
        copies.Replace([]);
        Assert.Equal((Color.Black, Color.Black), DrawCopies());

        (Color Left, Color Right) DrawCopies()
        {
            StartFrame();
            Frame.Clear(Color.Black);
            Frame.Draw(new CopiedMesh(Box, White.Texture, copies));
            Image picture = Draw();
            return (picture.GetPixel(Middle - 20, Middle), picture.GetPixel(Middle + 20, Middle));
        }
    }

    private static MeshCopy[] CreatePlaces()
    {
        return [.. Enumerable.Range(0, 300).Select(index => new MeshCopy(new Vector3((index * 37 % 101 * 6f) - 300f, 6f, (index * 61 % 83 * 6f) - 400f))
        {
            Rotation = Quaternion.CreateFromYawPitchRoll(index, 0.3f, 0.2f),
            Scale = new Vector3(0.5f + (index % 3 * 0.4f), 1f + (index % 2), 0.8f),
            Tint = new Color(0.4f + (index % 4 * 0.2f), 0.8f, 0.5f),
        })];
    }

    private static MeshData CreateLevel(float halfSize, float height)
    {
        return new MeshData(
            [CreateCorner(-halfSize, -halfSize), CreateCorner(-halfSize, halfSize), CreateCorner(halfSize, halfSize), CreateCorner(halfSize, -halfSize)],
            [0, 1, 2, 0, 2, 3]);

        MeshVertex CreateCorner(float x, float z) => new(new Vector3(x, height, z), Vector2.Zero, Color.White);
    }

    private static MeshData Move(MeshData data, Vector3 way)
    {
        return new MeshData([.. data.Vertices.ToArray().Select(vertex => vertex with { Position = vertex.Position + way })], data.Indices.ToArray());
    }

    private static Vector2 FindMiddle(Image picture)
    {
        (Vector2 first, Vector2 last) = FindEdges(picture);
        return (first + last) / 2f;
    }

    private static (Vector2 First, Vector2 Last) FindEdges(Image picture)
    {
        Vector2 first = new(float.MaxValue);
        Vector2 last = new(float.MinValue);

        foreach (Vector2 pixel in FindLitPixels(picture))
        {
            first = Vector2.Min(first, pixel);
            last = Vector2.Max(last, pixel + Vector2.One);
        }

        return (first, last);
    }

    private static Vector2 FindFarthest(Image picture, Vector2 from)
    {
        return FindLitPixels(picture).Select(pixel => pixel + new Vector2(0.5f)).MaxBy(pixel => Vector2.Distance(pixel, from));
    }

    private static IEnumerable<Vector2> FindLitPixels(Image picture)
    {
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (picture.GetPixel(x, y).Red > 0.4f)
                {
                    yield return new Vector2(x, y);
                }
            }
        }
    }
}
